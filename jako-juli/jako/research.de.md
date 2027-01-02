# Was erreicht Jako?

[English](research.md) · **Deutsch** · [Türkçe](research.tr.md)

[← Jako & Juli](../README.de.md) · [Jako](README.de.md) · [Wie Jako lernt](research.de.md) · [Tagebuch](diary.de.md) · [Juli](../juli/README.de.md) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

Neben dem Wassernapf liegt ein roter Gegenstand. Jako hört einen Laut. Später ist der Napf weg, der Gegenstand noch da. Was ist von dieser ersten Begegnung geblieben? Das ist ein Gedankenexperiment. Diese Szene haben wir nicht beobachtet.

| Frage | Was das Programm messen kann | Im Code |
|---|---|---|
| Kam die Höhle ins Blickfeld? | Sichtbare Bildpunkte und getrennt davon eine mögliche Landefläche. Ein Farbfleck allein sagt wenig über Wiedererkennen aus. | [Blickfeld](src/SpatialRetina.cs) · [Höhle](src/NestObservation.cs) |
| Kann Jako eine Form wiedererkennen? | Ein visuelles Muster und der letzte Kontakt damit. Ein Besuch reicht für Vertrautheit noch nicht aus. | [Formgedächtnis](src/FormMemory.cs) · [Verdeckung](tests/CoverMemoryChecks.cs) |
| Sagte ein Wort einen Zusammenhang voraus? | Ein Zeitfenster verbindet einen Laut mit passenden Seheindrücken. Mehrere Bilder können zum selben Ereignis gehören. Futter und Wasser sind vorgegebene Kategorien. | [Wortspuren](src/LanguageMemory.cs) · [Zeitfenster](src/ReceptiveMemory.cs) · [Tests](tests/ReceptiveChecks.cs) |
| Wie fühlt sich der Ast an? | Zwölf normierte Druckwerte pro Fuß. Zwei aufeinanderfolgende Muster können zunächst ähnliche Übergänge unterscheidbar machen. | [Griff](src/GripMemory.cs) · [Abfolge](src/GripSequence.cs) |
| Ist er gelandet? | Zielwahl, Abflug und bestätigte Landung haben eigene Zeitstempel. | [Flug](src/FlightMotor.cs) · [Landung](src/NestObservation.cs) |

## Eine halbe Sekunde bei zwei Tempi

Zwei aufeinanderfolgende Ausschnitte dauern je 500 ms. Bei einem Einsatz pro Sekunde belegt der erste **die Hälfte** des Abstands. Bei einem Einsatz alle vier Sekunden belegt er **ein Achtel**. Der Längenunterschied ist beide Male null. Hilft der Anteil bei der Vorhersage des nächsten Frequenzbands?

[Der Beobachter](src/CallFill.cs) teilt die Dauer von A durch den Abstand vom Beginn von A bis zum Beginn von B. Die [Erfassung](src/CallTransition.cs) legt die Vorhersage nach B fest, bevor C beginnt. Die Ausschnitte enthalten Randfenster. Der Rest des Abstands gibt daher keine verlässliche Auskunft über Stille. Für jede eingehende Bandverschiebung rechnet das Modell den Einfluss des Abstandskontrasts, seines Quadrats, des Dauerkontrasts und seines Betrags heraus. Frühere Fehler bestimmen das Gewicht des verbleibenden Anteils. Die [Anzeige](src/CareReading.cs) kann Anteil und Fehler zeigen. Das Modell behält die Schätzungen nur in der Sitzung und steuert keine Handlung.

**[Neue Frequenzbänder und ein anderes Tempo](tests/CallFillChecks.cs)**

Jede der 64 künstlichen Folgen wechselte nach 64 Gruppen in neue Bänder. Im gekoppelten Fall folgte auf zwei gleich lange Ausschnitte von je einem halben Einsatzabstand ein Schritt nach oben. Nach je einem Achtel ging es abwärts. Das Modell kannte die Gruppengrenzen nicht. Beide Spalten zählen alle folgenden Vorhersagen einschließlich der unveränderten. Nach jeder Auswertung ging das Lernen weiter. Ein kleinerer mittlerer Totalvariationsabstand über die drei Abschnitte des nächsten Spektrums ist besser.

| Muster | Vorhersagen | Bisheriges Modell | Mit Anteil |
|---|---:|---:|---:|
| Zusammenhang bleibt | 9.216 | 0,65826 | 0,55698 |
| Beim Wechsel alle Zeiten vervierfacht | 9.216 | 0,65844 | 0,56040 |
| Dauer unabhängig von der Richtung | 9.216 | 0,66415 | 0,66416 |
| Zusammenhang beim Wechsel umgekehrt | 9.216 | 0,66131 | 0,59266 |
| Durchgehend feste Dauer | 9.216 | 0,66986 | 0,66986 |

Beim Tempowechsel trafen vor dem ersten Gruppenende ungewohnte Abstände aufeinander. Alle 64 Vorhersagen blieben unverändert. Beim zweiten Ende sank der Fehler von 0,631 auf 0,371. Eine Umkehr des Zusammenhangs hatte ihren Preis. Beim ersten Ende **stieg der Fehler von 0,715 auf 0,983**.

[Erzeugte Schallwellen](tests/CallLengthWave.cs) durchliefen Segmentierung und Spektralkodierung. Bei 960 späteren Ausschnitten sank der Fehler mit Kopplung von 0,6602 auf 0,5781. Ohne Kopplung stieg er von 0,6659 auf 0,6670. [Eine unabhängige Rechnung](tests/CallLengthChecks.cs) nutzte für 42 Vergleiche über mehrere Bänder den ganzen bisherigen Verlauf. Die größte Abweichung bei Gewicht oder Fehler lag unter 3 × 10⁻¹⁴.

[Alex übertrug Größenvergleiche auf neue Beispiele](https://pubmed.ncbi.nlm.nih.gov/1935007/). Das gab den Anstoß zur Frage nach dem Transfer. [Zwei Sittiche unterschieden Tonlängen](https://pubmed.ncbi.nlm.nih.gov/690338/). [Zebrafinken übertrugen in einer Aufgabe die erkannte Regelmäßigkeit nicht auf ein anderes Tempo](https://pubmed.ncbi.nlm.nih.gov/25725348/). Anteil und Gewichtung sind Modellannahmen. Die Ergebnisse belegen keine entsprechende Fähigkeit bei Graupapageien oder in der laufenden Sitzung.

## Gleiche Drehung auf verschiedenen Bahnen

Beide Ellipsen drehen sich pro Schritt um 6°. Die letzten beiden Bilder sind identisch. Bei A wandert die Mitte weiter nach unten. Bei B kehrt sie auf die Ausgangshöhe zurück. Welche Bahn war nach den bisherigen Beobachtungen besser vorhersehbar?

![Drei Aufnahmen im Abstand von 200 ms. A wandert zweimal drei Pixel nach unten. B wandert drei Pixel nach oben und wieder zurück.](form-drift.svg)

Das [visuelle Gedächtnis](src/FormDrift.cs) lernt für die zuletzt gemessene Geschwindigkeit einen Faktor zwischen −1 und 1. Die Aufnahmezeiten bestimmen die Intervalle. Ein positiver Faktor sagt eine Fortsetzung voraus, ein negativer eine Umkehr. Für ein Schrittpaar braucht es drei eindeutige direkte Ansichten einer vertrauten länglichen Form. Ein erneut dargestelltes Bild zählt nicht mit. Raum und gemeinsame Szene haben für die Dauer der Sitzung getrennte Speicher.

**[Horizontal lernen, vertikal prüfen](tests/FormDriftChecks.cs)**

Auf 16 horizontale Beispiele je Form folgten [dieselben 991 Schlussbilder](tests/FormTurnChecks.cs) mit einer vertikalen Verschiebung. In jeder Bedingung gab es 480 direkte Treffer und 329 mögliche Drehungen. Die [Anzeige](src/CareReading.cs) vergleicht bei möglichen Drehungen die vorhergesagte Position mit der zuletzt beobachteten. Der Unterschied der Fehler muss mindestens ein Pixel betragen.

| Bisher horizontal | Vertikale Bahn | Stützt | Widerspricht | Offen von 329 |
|---|---|---:|---:|---:|
| Weiter | A | 325 | 0 | 4 |
| Weiter | B | 0 | 329 | 0 |
| Umkehr | A | 0 | 329 | 0 |
| Umkehr | B | 329 | 0 | 0 |
| Abwechselnd | A oder B | 0 | 0 | 329 |

**Was passiert, wenn die Vorhersage nicht mehr passt?** In einer getrennten Reihe künstlicher Verschiebungen musste der Faktor bei mindestens sechs effektiven Beispielen die letzte Position als Schätzung übertreffen. Wir gewichteten vergangene Fehler mit einer Zeitkonstante von 45 s und verlangten im zweiten Modell zusätzlich einen Vorteil mit 5 s Zeitkonstante. Sonst galt die letzte Position. Jede Zeile enthält den mittleren quadratischen Abstand in Pixel² für alle 6.144 vertikalen Vorhersagen nach dem horizontalen Lernen.

| Zweite Geschwindigkeit im Verhältnis zur ersten | Letzte Position | Konstante Geschwindigkeit | Nur 45 s | Beide Zeitskalen |
|---|---:|---:|---:|---:|
| Bleibt bei 70 % | 3,111 | 0,621 | 0,070 | 0,070 |
| Umkehr beim Wechsel | 3,113 | 18,066 | 1,975 | 1,446 |
| Vorzeichen durchgehend zufällig | 3,125 | 9,603 | 3,143 | 3,141 |
| Stillstand beim Wechsel | 0,060 | 6,291 | 0,498 | 0,156 |

Nach der Umkehr lag der Fehler mit beiden Zeitskalen bei den ersten acht Vorhersagen noch **1,848 Pixel²** über dem der letzten Position. Bei den letzten acht lag er 2,990 Pixel² darunter. Bei zufälligen Änderungen und Stillstand schnitt die letzte Position insgesamt besser ab.

[Alex übertrug einen Vergleich auf neue Beispiele](https://pubmed.ncbi.nlm.nih.gov/1935007/). Das regte den Achsenwechsel an. [Tauben verfolgten vorhersagbare und gemischte Geschwindigkeiten unterschiedlich](https://pubmed.ncbi.nlm.nih.gov/20658305/). Faktor, Zeitkonstanten und Pixelschwellen sind Modellannahmen. Auch Augenbewegungen verschieben das Bild. Die Schätzung legt keine Identität fest, verändert die gespeicherte Form nicht und steuert keine Bewegung.

## Ein neuer Abstand

Zum ersten Mal liegen zwischen zwei Hörsignalen 20 Sekunden. Helfen frühere Abstände von 16 und 24 Sekunden, die nächste Änderung des simulierten Stresswerts vorherzusagen?

Der [Beobachter](src/StressSpacing.cs) misst die Zeit zwischen den jeweils zweiten Körpermessungen zweier aufeinanderfolgender Episoden. Er gruppiert frühere Vorhersagefehler nach Sinneskanal, Stärkebereich, dem aktuell dominierenden Signal und danach, ob dieses Signal gleich blieb oder wechselte. Er lässt den gesuchten Abstand aus, interpoliert die mittleren Fehler seiner beiden nächsten ausreichend belegten Nachbarn und zieht den gewichteten Mittelwert über alle übrigen ausreichend belegten Abstände ab.

Jeder Nachbar braucht sechs effektive Beispiele. Pro geeignetem Paar mit gleichem Kanal, Stärkebereich und aktuell dominierendem Signal bleiben 97 % des bisherigen Gewichts erhalten. Der Beobachter prüft die Interpolation auch bei bekannten Abständen. Er legt die Schätzung bei der zweiten Messung fest. Erst nach sechs effektiven Vergleichen mit bestätigten Ergebnissen können frühere Fehler der Korrektur Gewicht geben. Die [Anzeige](src/CareReading.cs) bevorzugt die Schätzung für den genauen Abstand, sobald sie auswertbar ist.

**[Erste Begegnungen in künstlichen Folgen](tests/StressBetweenChecks.cs)**

Jede der 96 Folgen begann mit 384 Episoden in Abständen von 8, 16, 24 und 32 Sekunden. Bei größeren Abständen erzeugte das Modell bei der fünften Messung häufiger ein weiteres Signal. Danach kamen 12, 20 und 28 Sekunden jeweils einmal vor. Nach jedem Ergebnis konnte das Modell weiterlernen. Jede Zeile umfasst alle 288 Vorhersagen einschließlich der unveränderten. Ein kleinerer mittlerer quadratischer Fehler für die Änderung von Messung vier zu fünf ist besser. Die Einheit ist 10⁻⁸.

| Muster | Frühere Schätzung | Mit Interpolation | Angewandte Korrekturen |
|---|---:|---:|---:|
| Zusammenhang blieb bestehen | 5,919 | 5,603 | 199 |
| Zusammenhang kehrte sich bei neuen Abständen um | 5,946 | 6,338 | 188 |
| Zusammenhang verschwand | 5,946 | 6,075 | 194 |
| Durchgehend zufällig | 6,086 | 6,093 | 113 |
| Durchgehend gegenläufig bei Wiederholung und Wechsel | 6,079 | 6,052 | 154 |

In der ersten Zeile sank der Fehler in 65 von 96 Folgen. Bei unerwarteter Umkehr stieg der mittlere Fehler. In getrennten Kontrollen gab es außerhalb des beobachteten Bereichs, bei unpassenden Signalfolgen oder nach dem Lernen mit nur zwei Randwerten keine Korrektur. Eine unabhängige Rechnung bestätigte 692 Schätzungen mit einer Abweichung unter 3 × 10⁻¹⁶.

**Was lässt sich übertragen?** [Alex verglich auch neue Beispiele nach ihrer relativen Größe](https://pubmed.ncbi.nlm.nih.gov/1935007/). Diese Frage der Übertragung prägte den Versuch. Bei einer anderen Aufgabe [übertrugen Zebrafinken die Regelmäßigkeit nicht auf ein neues Tempo](https://pubmed.ncbi.nlm.nih.gov/25725348/). Eine [Studie an Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) maß Corticosteronmetaboliten im Kot. Keine dieser Studien kalibriert den Stresswert, die Interpolation oder die Zeitskala. Der Beobachter behält die Daten nur für die Sitzung und greift nicht in Entscheidungen ein.

## Länger oder kürzer

Erst kurz, dann lang. Oder erst lang, dann kurz. In beiden Fällen ändert sich die Dauer. Hilft der Betrag dieser Änderung, das Spektrum des nächsten Lauts vorherzusagen, wenn die Richtung wenig verrät?

![Vier künstliche Paare. Verlängern und Verkürzen ergeben entgegengesetzte Kontraste mit Betrag 0,60. Gleiche Längen ergeben in beiden Fällen null.](call-magnitude.svg)

Für zwei abgeschlossene Ausschnitte gilt `d = (zweite Länge − erste Länge) / (zweite Länge + erste Länge)`. Das [Hörgedächtnis](src/CallLength.cs) verwendet den Teil von `|d|`, der nach Berücksichtigung des Kontrasts der Einsatzabstände, seines Quadrats und des vorzeichenbehafteten Längenkontrasts übrig bleibt. Bei nur zwei verschiedenen Werten von d beschreibt bereits eine Gerade beide Beträge. Dann entfällt die zusätzliche Korrektur. Frühere Fehler bestimmen das Gewicht vor Beginn des nächsten Lauts.

**[Übertragung auf einen anderen Frequenzbereich](tests/CallMagnitudeChecks.cs)**

Wir erzeugten Gruppen aus drei Spektren. Die ersten beiden belegten dasselbe Band. In der ersten Zeile ging es beim dritten nach ungleichen Längen ein Band aufwärts und nach gleichen ein Band abwärts. Nur der Testgenerator kannte diese Anordnung. Jede Zeile umfasst 64 Folgen und alle 9.216 Vorhersagen im neuen Bereich, auch jene ohne zusätzliche Korrektur. Der Fehler ist der über drei Abschnitte gemittelte Totalvariationsabstand. Kleinere Werte sind besser.

| Zusammenhang in der Testfolge | Mit Vorzeichen | Zusätzlich mit Betrag |
|---|---:|---:|
| Änderung in beiden Richtungen sagt den Schritt voraus | 0,6708 | 0,5750 |
| Gleicher Zusammenhang, Ausschnitte um ein Viertel kürzer | 0,6708 | 0,5750 |
| Längen unabhängig vom Schritt gezogen | 0,6732 | 0,6737 |
| Richtung bestimmt den Schritt, bei gleicher Länge entscheidet der Zufall | 0,6319 | 0,6328 |
| Zusammenhang im neuen Bereich umgekehrt | 0,6705 | 0,6089 |

**Der erste Fehler zählt.** Bei umgekehrtem Zusammenhang stieg der Fehler am ersten Gruppenende von 0,726 auf 0,975. Über alle 3.072 Enden sank er bei fortlaufendem Lernen von 0,673 auf 0,489. Eine [unabhängige Rechnung aus der vollständigen Vorgeschichte](tests/CallLengthChecks.cs) bestätigte Gewichte und Fehler für 43 Vorhersagen mit einer Abweichung unter 2 × 10⁻¹³.

**[Aus künstlichen Tonsignalen](tests/CallLengthWave.cs)** schnitt die Erkennung Abschnitte von 320 oder 640 ms aus. Bei 960 späteren Lauten fiel der Fehler von 0,667 auf 0,593. Alle acht Folgen verbesserten sich. Bei unabhängig gezogenen Längen verbesserten sich nur zwei. Die mittleren Fehler betrugen 0,6697 und 0,6694.

[Alex übertrug einen relativen Größenvergleich auf neue Gegenstände](https://pubmed.ncbi.nlm.nih.gov/1935007/). Das regte den Wechsel des Frequenzbereichs an. [Zwei Wellensittiche unterschieden Tondauern](https://pubmed.ncbi.nlm.nih.gov/690338/). Keine der Arbeiten belegt diesen Mechanismus bei Graupapageien. Die [Anzeige](src/CareReading.cs) kann den letzten Fehler zeigen. Das Gedächtnis dieser Sitzung hat keinen Einfluss auf die Handlungswahl. Die Prüfung verwendete künstliche Daten ohne Wiedergabe oder Mikrofonzugriff.

## Wenn sich dieselbe Form dreht

Eine Ellipse kippt um 12°. Am letzten Bild allein lässt sich kaum erkennen, ob sich die erste Ellipse gedreht hat oder ob jetzt eine zweite, anders geneigte zu sehen ist. Was verraten die Bilder davor?

[Alex verglich Merkmale von Gegenständen](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Griffin übertrug Formbezeichnungen auf Bilder mit unvollständigen Konturen](https://pubmed.ncbi.nlm.nih.gov/27206312/). Beide waren Graupapageien. In einer [Studie an Tauben](https://pubmed.ncbi.nlm.nih.gov/19364233/) sank die Erkennungsleistung mit zunehmender Drehung in die Tiefe. Hier dreht sich die Form **in der Bildebene**. Die Arbeiten regen dazu an, Unterscheidung und Übertragung getrennt zu prüfen. Aus ihnen stammen keine Zeit- oder Winkelgrenzen des Modells.

Das [Formgedächtnis](src/FormTurn.cs) schätzt die Winkelgeschwindigkeit aus mindestens zwei benachbarten, länglichen Ansichten, die direkt zu einer gelernten Form passen. Weicht die nächste Ansicht nur in der Ausrichtung ab, müssen die übrigen Merkmale weiterhin genau einen Kandidaten ergeben. Der Vorhersagefehler darf höchstens 2° betragen und muss kleiner als die Hälfte des Fehlers bei angenommener Ruhe sein. Maßgeblich sind die Aufnahmezeiten, auch wenn ein altes Bild erneut erscheint. Das sind technische Festlegungen.

| [Dieselben 991 Schlussbilder](tests/FormTurnChecks.cs) | Direkt erkannt | Zusätzlich mögliche Drehungen |
|---|---:|---:|
| Halber Winkel, dann weitere 200 ms | 480 | 329 |
| Gleiche Bilder, letzter Abstand 150 ms | 480 | 230 |
| Gleiche Bilder, letzter Abstand 60 ms | 480 | 0 |
| Erster Schritt in Gegenrichtung, 200 ms | 480 | 0 |
| Erstes Bild wiederholt, 200 ms | 480 | 0 |

Bei den [Ellipsen aus dem früheren Versuch](tests/FormAxisChecks.cs) war jeweils eine Ausrichtung gespeichert. Die Gesamtdrehung betrug 7–15°, der erste Abstand 200 ms. Vier Zwischenbilder erfüllten die Messkriterien nicht und blieben in der Gesamtzahl. Bei 150 ms lag ein mäßiger Geschwindigkeitswechsel oft noch innerhalb der Toleranz. Ein Austausch mit identischer Bildfolge bliebe ebenfalls unentdeckt.

Die [Anzeige](src/CareReading.cs) führt die Vermutung für die aktuelle Aufnahme getrennt auf. Sie liefert keine Grundlage für weitere Vorhersagen, verändert die gespeicherte Form nicht und steuert keine Handlung. Ein Vergleich prüfte den gespeicherten Zustand vor und nach der Abfrage. Alle Eingaben waren synthetisch.

## Acht oder vierundzwanzig Sekunden

Zwischen zwei internen Hörsignalen liegen acht Sekunden. Würden dieselben Signale im Abstand von 24 Sekunden eine andere Änderung des simulierten Stresses erwarten lassen? Der [bisherige Vergleich](src/StressOrder.cs) prüfte die **Reihenfolge** bei gleichem Abstand. Ein Muster, das für Wiederholungen und Wechsel gleichermaßen gilt, konnte ihm entgehen.

Die [neue Schätzung](src/StressSpacing.cs) lernt aus den Fehlern der bisherigen Vorhersage einschließlich eines möglichen Beitrags der Reihenfolge. Sie vergleicht den mittleren Fehler bei diesem Abstand mit dem Mittel über alle Abstände für denselben Sinneskanal, denselben Stärkebereich und das aktuell stärkere Eingangssignal. Nötig sind jeweils sechs effektive Beispiele bei diesem und bei anderen Abständen. Als Abstand zählt die Zeit zwischen den zweiten Körpermessungen zweier aufeinanderfolgender bestätigter Episoden. Sie sagt nichts über die Dauer von Stille aus.

**[Ergebnisse der Simulation](tests/StressSpacingChecks.cs)**

Jede Zeile umfasst 48 neue Durchläufe mit je 320 anfänglichen Begegnungen und 160 Vorhersagen bei einer neuen Signalstärke. Die Wahrscheinlichkeit eines späteren Anstiegs lag, sofern nicht anders angegeben, nach 24 Sekunden bei 0,8 und nach acht Sekunden bei 0,2. Angegeben ist der mittlere quadratische Fehler für die Änderung von Messung vier zu fünf in Einheiten von 10⁻⁸. Alle 7.680 Vorhersagen zählen, auch wenn die frühere Schätzung stehen blieb.

| Späteres Muster | Bisher | Mit Abstand | Bessere Durchläufe |
|---|---:|---:|---:|
| Unverändert | 5,444 | 3,774 | 48 |
| Umgekehrt | 5,440 | 5,169 | 39 |
| Zusammenhang verschwunden | 5,459 | 5,691 | 0 |
| Neue Abstände von 10 und 26 Sekunden | 5,437 | 4,153 | 48 |
| Durchgehend zufällig | 5,452 | 5,461 | 7 |
| Nur die Reihenfolge zählte | 3,656 | 3,655 | 13 |
| Reihenfolge und Abstand fielen immer zusammen | 5,411 | 3,733 | 48 |

**Wenn die Erinnerung täuscht.** Nach der Umkehr stieg der Fehler bei den ersten 16 Vorhersagen um 3,070 und sank bei den letzten 16 um 1,522 in denselben Einheiten. Verschwand der Zusammenhang, gewann die frühere Schätzung in jedem Durchlauf. Fielen Reihenfolge und Abstand zusammen, ließ sich das Ergebnis vorhersagen, aber keiner der beiden Eigenschaften eindeutig zuschreiben. Bei allen 96 ersten Begegnungen mit neuen Abständen blieb die Korrektur aus.

Mit jedem bestätigten Paar bleiben 97 % des Gewichts der älteren Beispiele erhalten. Frühere Fehler auf denselben Beispielen bestimmen, wie viel der gemessenen Differenz die Schätzung übernimmt. Aus Vorvergleichen stammt eine Dämpfung im Umfang von vier Beispielen des bisherigen Fehlers. Eine unabhängige Rechnung bestätigte 1.312 Schätzungen mit Abweichungen unter 2 × 10⁻¹⁵. Die [Anzeige](src/CareReading.cs) zeigt die bei Messung zwei festgehaltene Vorhersage. Der Sitzungsspeicher enthält keine Tonaufnahmen und ändert weder Stress noch Entscheidungen.

[Alex’ Übertragung von Größenurteilen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte die neuen Beispiele an. [Zebrafinken](https://pubmed.ncbi.nlm.nih.gov/25725348/) hatten in einer anderen Aufgabe Schwierigkeiten mit Tempowechseln. Bei [Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) wurden Hormonabbauprodukte im Kot gemessen. Aus diesen Arbeiten lassen sich die Zeitabstände und die Stressskala des Modells nicht ableiten.

## Der Streifen hinter der Blende

![Die blauen Streifen A und B haben unterschiedliche Neigungen. Bei X verdeckt eine Blende zehn von 36 Spalten. Die Achsen von A und X liegen gerundet bei 11,42 Grad.](form-axis.svg)

**X zeigt einen Teil von A.** Hatte der Speicher nur B gelernt, akzeptierte er bisher auch X. Mit der Neigung der sichtbaren Fläche stieg der Abstand zwischen B und X von 0,241 auf 0,354 und überschritt die Grenze von 0,255. Nach zwei Begegnungen mit beiden Streifen hielt der [neue Speicher](src/FormMemory.cs) sie auseinander und erkannte beide bei teilweiser Verdeckung wieder.

| [768 simulierte Szenen je Vergleich](tests/FormFlankChecks.cs) | Bisher | Mit Ausrichtung |
|---|---:|---:|
| Gleicher Streifen unter der Blende, direkte Treffer | 591 | 591 |
| Gleicher Streifen, vorläufige Zuordnungen | 177 | 177 |
| Andere Neigung unter der Blende, direkte Zuordnungen | 638 | 221 |
| Andere Neigung, vorläufige Zuordnungen | 34 | 0 |

**Was kostet die Unterscheidung?** [Je zwei Ellipsen](tests/FormAxisChecks.cs) unterschieden sich um 7–15° in der Ausrichtung. Dann verkleinerten wir sie um ein Viertel und verschoben sie im Pixelraster. Bei 33 von 1.024 Paaren war mindestens eine Ansicht zu klein für die Auswertung. Unter den übrigen 991 stieg die Zahl der Paare mit zwei korrekten Zuordnungen von **150 auf 495**. Bei den fast kreisrunden Ellipsen gelang die Unterscheidung in keinem Paar.

Dreht sich derselbe Gegenstand, kann die Empfindlichkeit stören. War nur eine Ausrichtung gespeichert, sank die Zahl der Treffer bei gedrehter Ellipse von 817 auf 480. Beim ursprünglichen Winkel blieb sie bei 985. Unter einer Blende entfielen außerdem drei vorläufige Treffer bei 1.024 unregelmäßigen Flächen und einer bei 1.024 welligen Bändern.

**Was bleibt gespeichert?** [Zwei Zahlen](src/FormAxis.cs) beschreiben die Längsachse und wie deutlich sie hervortritt. Sie ergeben sich aus der Verteilung der sichtbaren Pixelfläche auf der Netzhautebene. Ein Kreis trägt keine Richtung bei. Die [Ergänzung hinter der Blende](src/FormGap.cs) arbeitet mit einer Kopie. Nur gemessene Ausrichtungen aus bestätigten Begegnungen gelangen in den Speicher. Ältere Einträge behalten ihre Besuchszähler. Die Versuche mit künstlichen Daten ließen die laufende Sitzung und die Handlungswahl unverändert.

[Alex verglich Merkmale von Gegenständen](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Griffin sah teilweise verdeckte Formen](https://pubmed.ncbi.nlm.nih.gov/27206312/). Eine [Studie an Tauben](https://pubmed.ncbi.nlm.nih.gov/3365942/) untersuchte Ausrichtung und Spiegelung. Die Schwellenwerte der Software sind technische Annahmen. Daraus lässt sich keine Winkelauflösung für Graupapageien ablesen.

## Wenn die Vorhersage nicht mehr passt

Der Durst ist stärker als das Stresssignal und der Schlafdruck größer als der Hunger. Nach einem bestimmten Reiz glichen starke Anstiege einiger Bedürfnisse früher starke Rückgänge anderer aus. Nun kündigt dieselbe Konstellation viel kleinere Änderungen an. Wie lange führt die alte Zuordnung in die Irre?

Im [Modellversuch](tests/OffsetFeedbackChecks.cs) wechselten sich zwei Reize ab. Nur beim ersten konnte sich die Zuordnung umkehren. Die sechs Bedürfnisse variierten bei gleicher Gesamtbelastung. Der Beobachter kannte weder die beiden Vergleiche noch die Wechselzeitpunkte. Bei gleicher Vorgeschichte war seine erste Prognose in allen vier Varianten identisch.

![Mittlerer quadratischer Fehler nach einer Umkehr. Die angepasste Prognose beginnt schlechter, schneidet aber in jeder Gruppe von 32 Beobachtungen im Mittel besser ab.](order-feedback.svg)

**A** verwendet die bisherige Prognose. **B** berücksichtigt zusätzlich die jüngsten Fehler für diesen Reiz. Bei einer Umkehr alle 256 Begegnungen war B im ersten Versuch im Mittel schlechter (**0,550** gegenüber **0,398** bei 48 Wechseln). Links steht dieser erste Versuch für sich, rechts zählt er zur ersten Gruppe. Bei den Begegnungen 225–256 lagen die Fehler bei **0,113** und **0,163**.

| Erster Reiz | Mittlerer quadratischer Fehler A | Fehler B | Durchläufe mit Vorteil für B |
|---|---:|---:|---:|
| Stabile Zuordnung | 0,14263 | 0,10437 | 24/24 |
| Umkehr alle 8 Begegnungen | 0,25811 | 0,25977 | 1/24 |
| Alle 64 | 0,26023 | 0,25570 | 24/24 |
| Alle 256 | 0,22606 | 0,18891 | 24/24 |

Jede Zeile umfasst 12.288 Prognosen nach je 480 anfänglichen Beobachtungen beider Reize pro Durchlauf. Schnelle Wechsel schadeten B beim ersten Reiz. Beim zweiten blieb im Mittel ein Vorteil. Bei [zufälligen Ergebnissen](tests/OffsetOrderStudy.cs) stieg der Fehler leicht von 0,34115 auf 0,34187.

**Wie der Beobachter lernt.** Der [Sitzungsspeicher](src/OffsetOrder.cs) passt zwei Gewichte gemeinsam an. Eines erfasst die relative Stärke einzelner Bedürfnisse, das andere deren Zusammenspiel. Wiederholte Fehler können das Vorzeichen beider Gewichte ändern. Pro Einheit an Evidenz bleiben in der kurzen Historie 85 % des Gewichts erhalten. Die [Anzeige](src/CareReading.cs) vergleicht die Wurzeln der mittleren quadratischen Fehler für dieselben früheren Prognosen mit 97 % Gewichtserhalt. Beide Werte sind Modellannahmen. Wiederholte Meldungen und eine höhere Abtastrate von 40 statt 4 Hz ließen die geprüften Schätzwerte, die gespeicherte Schaltung und den Aktionszustand unverändert.

[Alex’ Übertragung auf neue Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) und [Umkehrlernen mit Farben bei zwei anderen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29656091/) regten die Vergleiche an. Diese Studien belegen den hier verwendeten Mechanismus bei Graupapageien nicht. Die Rechnung beschreibt simulierte Bedürfnisse und greift nicht in die Handlungswahl ein.

## Wie lange der Ton dauert

Drei Töne beginnen in gleichen Abständen. Der zweite dauert dreimal so lange wie der erste. Hilft das bei der Vorhersage des nächsten Spektrums? Die [Segmentierung](src/Hearing.cs) behält vor und nach jedem Ton auch leise Abschnitte. Der Beobachter kennt die Länge des so entstandenen Ausschnitts.

![Die grünen Töne dauern 160, 480 und 280 ms, die blauen Ausschnitte 320, 640 und 440 ms. Nach dem mittleren Ausschnitt bleiben 480 ms.](call-length.svg)

**Von den Abtastwerten zur Vorhersage.** Wir ließen [künstliche Wellenformen](tests/CallLengthWave.cs) im Arbeitsspeicher segmentieren und spektral kodieren. Jede der acht Folgen wechselte nach 56 Gruppen in einen neuen Frequenzbereich. Der Beobachter bekam keine Gruppenmarken. Über die folgenden 960 Töne sank der mittlere Fehler mit der Längeninformation von **0,638 auf 0,523**. Alle acht Folgen profitierten. Bei zufälliger zyklischer Verschiebung der drei Längen pro Gruppe ergaben beide Verfahren 0,638. Der Fehler ist der über drei Tonabschnitte gemittelte Totalvariationsabstand. Null bedeutet volle Übereinstimmung.

**Wie viel Zeit bleibt?** Wir berechneten dieselbe Folge von 288 Ausschnitten mit zwei künstlichen Verarbeitungszeiten. War die Vorhersage einen Abtastschritt vor Ende der kürzesten Lücke fertig, blieben 285 vollständige Viererfolgen. Einen Abtastschritt zu spät blieb keine übrig, obwohl noch 191 Paare vorlagen. Die Lücke von 480 ms gehört zu diesem Beispiel. Am laufenden Gerät haben wir keine Latenz gemessen.

**Ein Muster kann täuschen.** Ein [weiterer Versuch mit künstlichen Spektren](tests/CallLengthStudy.cs) umfasste 64 Folgen pro Bedingung. Bei einem wiederkehrenden Muster sank der Fehler über 9.216 Vorhersagen von 0,656 auf 0,522. In 964 Fällen blieb die bisherige Schätzung bestehen. Verschoben wir die Längen im neuen Bereich um eine Position, stieg der Fehler am ersten Gruppenende von 0,649 auf 0,936. Selbst über alle 3.072 Gruppenenden stieg er von 0,549 auf 0,556.

**Helfen beide Zeitangaben zusammen?** In zwei Vergleichsreihen verlängerten wir vor etwa der Hälfte der Gruppen den Einsatzabstand. Nur die Anordnung der Ausschnittslängen unterschied sich zwischen den Zeilen. Jede Zeile umfasst 9.216 Vorhersagen.

| Ausschnittslängen | Spektrum | + Einsatzabstände | + Ausschnittslängen |
|---|---:|---:|---:|
| Wiederkehrend | 0,656 | 0,620 | 0,542 |
| Zufällig verschoben | 0,656 | 0,620 | 0,621 |

In einer weiteren Kontrolle erklärte das Modell der Einsatzabstände schon sämtliche Längenkontraste. Der Beobachter nahm keine zusätzliche Korrektur vor.

Der [Sitzungsspeicher](src/CallLength.cs) teilt die Differenz der letzten beiden abgeschlossenen Ausschnittslängen durch ihre Summe. Für jeden Abschnitt und jede eingehende Bandverschiebung zieht er ab, was eine quadratische Anpassung an die [Einsatzabstände](src/CallSpacing.cs) bereits erklärt. Nur die übrige Variation kann neue Information liefern. Frühere Fehler bestimmen das Gewicht vor dem nächsten Ton. Eine [unabhängige Rechnung](tests/CallLengthChecks.cs) bestätigte 44 Vorhersagen mit Abweichungen unter 6 × 10⁻¹⁵. Nur die [Anzeige](src/CareReading.cs) nutzt das Ergebnis.

Arten und Aufgaben unterscheiden sich. [Zwei Wellensittiche](https://pubmed.ncbi.nlm.nih.gov/690338/) unterschieden Tonlängen. [Alex’ Größenvergleich](https://pubmed.ncbi.nlm.nih.gov/1935007/) gab die Anregung zum Übertragungstest. Keine der Studien belegt diesen Mechanismus bei einem Graupapagei.

## Wenn zwei Vergleiche übereinstimmen

Der Durst ist stärker als das Kontaktbedürfnis. Lässt sich daraus vorhersagen, wie stark die Zunahme einiger Bedürfnisse die Abnahme anderer ausgleicht? In unserem synthetischen Beispiel kommt es auch darauf an, ob die Müdigkeit das Stresssignal übersteigt. In allen vier Fällen bleibt die Gesamtlast gleich. Die Nettoänderung beträgt null.

![Bei Reiz A liegen die höheren Schätzungen oben links und unten rechts, bei B in den anderen beiden Feldern.](order-interaction.svg)

**So liest man die Felder.** Die Zeilen vergleichen Durst mit Kontaktbedürfnis, die Spalten Müdigkeit mit Stress. Die erste Zeile und die erste Spalte bedeuten jeweils „kleiner als“. Jede Zahl ist der Mittelwert aus 48 Schätzungen in quadrierten Modelleinheiten. Bei Reiz A ging ein stärkerer Ausgleich mit gleichen Vergleichszeichen einher, bei B mit entgegengesetzten. Der [Beobachter](src/OffsetOrder.cs) kannte weder die relevanten Paare noch die Regel.

Im [Training](tests/OffsetJointStudy.cs) fehlten die vier Rangfolgen ebenso wie ihre vollständigen Umkehrungen. Nach 800 Beispielen pro Durchlauf änderten wir die Werte. Zwischen den acht Abfragen gab es keine Rückmeldung. Mit getrennten Beiträgen lagen die Schätzungen durchweg bei etwa 0,837. Mit Wechselwirkungen lagen in allen 96 Vierergruppen beide hohen Schätzungen über beiden niedrigen. Den höheren Zielwert von 1,631 unterschätzte das Modell weiterhin. Der niedrigere betrug 0,473.

**Hängt der Erfolg von diesen vier Rangfolgen ab?** Mit anderen Paaren (Hunger und Schlafbedarf, Kontaktbedürfnis und Müdigkeit) teilten wir alle 720 Rangfolgen in fünf Gruppen auf. Jede blieb mit ihrer Umkehrung in derselben Gruppe. Bei jeder unbekannten Rangfolge fragten wir, welcher Reiz mehr Ausgleich erwarten ließ. Getrennte Beiträge ergaben 290 richtige Zuordnungen, Wechselwirkungen 710. Alle zehn Fehler lagen unter den 384 Fällen mit mindestens einem Paar auf benachbarten Rangplätzen.

**Wenn die Erfahrung täuscht.** In [drei weiteren Reihen](tests/OffsetOrderStudy.cs) mit je 13.824 Vorhersagen lernte das Modell nach jeder Schätzung weiter. Bei stabilem Zusammenhang sank der mittlere quadratische Fehler von 0,34177 auf 0,24881. Bei unabhängigen Ergebnissen betrugen die Werte 0,34107 und 0,34115. Nach einer Umkehr stieg der Fehler in den ersten 48 Vorhersagen pro Durchlauf von 0,3465 auf 0,3871. In den letzten 48 sank er von 0,3407 auf 0,3153. Über die gesamte Umkehrreihe lag das bisherige Verfahren knapp vorn. Alle Fälle ohne Korrektur gingen in die Auswertung ein.

Für jeden Reiz schätzt das Modell den verbleibenden Fehler mit 21 Produkten der sechs relativen Werte einschließlich ihrer Quadrate. Nur frühere Fehlerpaare bestimmen das Gewicht. Bei unzureichender Erfahrung bleibt die bisherige Schätzung bestehen. Eine [unabhängige Rechnung](tests/OffsetOrderChecks.cs) mit allen 36 Produkten bestätigte 231 Vorhersagen mit Abweichungen unter 5 × 10⁻¹⁵. Dieser Speicher gilt für eine Sitzung und versorgt allein die [Anzeige](src/CareReading.cs).

Die Prüfung mit neuen Werten greift die Frage der Übertragung aus [Alex’ Größenvergleich](https://pubmed.ncbi.nlm.nih.gov/1935007/) auf. Eine [Studie an Tauben](https://pubmed.ncbi.nlm.nih.gov/16812617/) untersuchte mehrere Fotomerkmale und kehrte die Zuordnung eines Merkmals um. Keine der beiden Studien erfasste Wechselwirkungen zwischen inneren Belastungen. Aus den Softwaretests lässt sich kein Erleben eines Papageis ableiten.

## Zwei Enden eines Streifens

![Ein bekannter blauer Streifen, seine Enden neben einer näheren grauen Fläche und eine mögliche Fortsetzung als Schraffur.](form-flanks.svg)

**A** zeigt den Streifen bei zwei früheren Begegnungen. **B** zeigt die aktuelle Sicht. Keine waagerechte, senkrechte oder um 45° geneigte Linie folgt dem schmalen Streifen durch die Lücke. Die Schraffur in **C** zeigt eine mögliche Kontur. Eine Biegung oder zwei getrennte Stücke könnten in B genau gleich aussehen.

Der [visuelle Vergleich](src/FormFlanks.cs) prüft jetzt an **allen** sichtbaren Querschnitten, ob beide Kanten höchstens ein Pixel von einer Geraden abweichen. Er setzt eine einzige Lücke, mindestens drei Querschnitte auf jeder Seite und dieselbe nähere 3D-Fläche über dem ergänzten Bereich voraus. Die ergänzte Fläche darf die sichtbare nicht übersteigen. Das [Gedächtnis](src/FormMemory.cs) verwendet die gemessene Farbe und zählt übereinstimmende Hinweise nur einmal. Widersprüche verwerfen den Vorschlag. Bei abgeschalteter Ergänzung waren die gespeicherten Daten identisch.

| [Synthetische Ansichten](tests/FormFlankChecks.cs) | Direkte Treffer | Vorläufige Treffer vorher → nachher |
|---|---:|---:|
| Gleicher Streifen, mittig verdeckt, 384 | 196 | 20 → 188 |
| Umgekehrte Steigung, 384 | 8 | 0 → 0 |
| Gleicher Streifen, seitlich verdeckt, 768 | 591 | 49 → 177 |
| Andere Steigung, seitlich verdeckt, 768 | 638 | 10 → 34 |

**Kleine Unterschiede in der Steigung waren besonders schwierig.** Die 24 zusätzlichen Fehlzuordnungen betrafen ausschließlich Paare, die das Modell schon bei freier Sicht verwechselte. Es unterschied nur 24 der 768 vollständigen Paare. Pro Vergleich war eine Ansicht gespeichert. Bei den früheren [Wellenformen](tests/FormDiagonalStudy.cs) und [unregelmäßigen Flächen](tests/FormBandChecks.cs) lieferte das neue Verfahren keine Vorschläge.

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) gaben den Anstoß, ein Merkmal zu variieren. Die [Studie mit Griffin](https://pubmed.ncbi.nlm.nih.gov/27206312/) untersuchte teilweise verdeckte Formen bei einem anderen Graupapagei. [Prägungsversuche mit Küken](https://pubmed.ncbi.nlm.nih.gov/8532500/) bieten einen Vergleich mit einer anderen Art. Die Pixelgrenzen sind technische Annahmen. Die Prüfungen liefen getrennt von der aktiven Sitzung und griffen in keine Entscheidung ein.

## Zwei Ringe im Gedächtnis

Diese blauen Ringe haben fast dieselbe Fläche. Im größeren Bild belegt A 340 Pixel und B 342. Sie unterscheiden sich darin, wo sich der Rand biegt.

![Versuch 24. A hat drei Ausbuchtungen, B vier. Beide erscheinen erst auf 33 mal 33 und dann auf 23 mal 23 Bildpunkten.](form-detail.svg)

In diesem Beispiel stieg der Abstand zwischen den größeren Formen von 0,240 auf 0,270. Die Grenze für das Zusammenfassen ähnlicher Ansichten blieb bei 0,255. Das [visuelle Gedächtnis](src/FormMemory.cs) behielt zwei Einträge und ordnete beide kleineren Ringe richtig zu.

**[Wie oft gelang das?](tests/FormDetailStudy.cs)** Bei zwei Begegnungen erschienen die beiden Ringe jedes der 512 künstlichen Paare zusammen. Zwischen den Aufnahmen kehrten wir ihre Reihenfolge um. Dann zeigten wir die kleineren Ringe einzeln. In **118 Paaren** blieben zwei Einträge erhalten und beide Zuordnungen gelangen. Zuvor waren es **76**. Bei zwei gefestigten Einträgen gab es keine Verwechslung. Die übrigen 394 Paare trennte auch das neue Verfahren nicht. Daraus lässt sich keine Fähigkeit zum Zählen von Ausbuchtungen ableiten.

**Verluste bei Verdeckung.** Im [früheren Versuch mit einem Streifen](tests/FormDiagonalStudy.cs) verglichen wir dieselbe Eingabe mit einer bekannten Form anhand von zehn oder dreizehn Konturwerten. Jede Zeile umfasst 1.024 Versuche. Direkte Treffer und mögliche Fortsetzungen sind getrennt aufgeführt. In den letzten beiden Zeilen sind die Formen verschieden. Dort sind weniger Treffer besser.

| Hinter dem Streifen | Direkt, 10 → 13 | Möglich, 10 → 13 |
|---|---:|---:|
| Gleiches gewelltes Band | 815 → 815 | 116 → 107 |
| Gleiche unregelmäßige Fläche | 740 → 731 | 180 → 167 |
| Gespiegelte Fläche | 85 → 44 | 0 → 0 |
| Umgekehrte Biegung | 551 → 506 | 36 → 25 |

Die [drei neuen Messwerte](src/FormOutline.cs) vergleichen abwechselnde Zeilen in äußeren und inneren Spalten, tauschen für den zweiten Vergleich die Achsen und erfassen einen Schachbrettkontrast. Alle verwenden Flächen im selben 4-mal-4-Raster. Nur bestätigte sichtbare Ansichten liefern Lernwerte. [Speichertests](tests/FormDetailChecks.cs) zeigten, dass ältere Einträge diese Werte erst bei neuen Begegnungen erwerben. Frühere Besuche und erneutes Zeichnen zählen dafür nicht. Vermutete Konturen gehen nicht ins Gedächtnis ein.

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) aus der Forschung zu *The Alex Studies* regten an, ein Merkmal zu ändern. [Griffin](https://pubmed.ncbi.nlm.nih.gov/27206312/), ein anderer Graupapagei, sah teilweise verdeckte Vielecke. Bei [Tauben](https://pubmed.ncbi.nlm.nih.gov/25447512/) wurden Bilder nach räumlichen Frequenzen gefiltert. Raster und Schwellen sind Modellannahmen. Die getrennten Prüfungen änderten weder die laufende Sitzung noch die Auswahl einer Reaktion.

## Welches Bedürfnis war stärker

Wir vertauschen die Ausgangswerte für Müdigkeit und das Stresssignal, in das auch die Empfindungen am Gefieder eingehen. Die Gesamtlast bleibt gleich. Ändert sich die Vorhersage darüber, wie stark gegenläufige Änderungen der Bedürfnisse einander aufheben?

**[Zwei gegensätzliche Erfahrungen](tests/OffsetOrderStudy.cs)**

Bei Reiz A ging ein höherer Müdigkeitswert mit stärkerem Ausgleich einher, bei B war es umgekehrt. Nach 600 synthetischen Episoden fragten wir vier Kombinationen mit neuen Werten ab. Das Modell erfuhr keines der vier Ergebnisse. Die Tabelle zeigt Mittelwerte aus 48 Durchläufen. Pro Reiz tauschen nur die beiden genannten Werte ihre Plätze.

| Reiz | Bisherige Schätzung in beiden Fällen | Müdigkeit höher | Stresssignal höher |
|---|---:|---:|---:|
| A | 0,836 | 1,240 | 0,429 |
| B | 0,834 | 0,443 | 1,246 |

Die Richtung stimmte in allen 96 Vergleichen. Den größeren Ausgleich von 1,631 unterschätzte das Modell dennoch. Die Zahlen beziehen sich auf Änderungen der quadrierten Modellwerte bei einer Nettoänderung von null.

**Wenn Erfahrung in die Irre führt.** In einer weiteren Reihe stand jeder von drei Reizen für ein anderes Paar von Bedürfnissen. Nach 600 Beispielen änderten wir alle sechs Werte und bewerteten in 48 Durchläufen jeweils die nächsten 288 Vorhersagen. Bei stabiler Beziehung sank der mittlere quadratische Fehler von 0,341 auf 0,123. Bei unabhängigen Ergebnissen lagen beide Schätzungen bei 0,341. Hing das Ergebnis davon ab, ob zwei Vergleiche übereinstimmten, brachte die lineare Korrektur ebenfalls keinen Vorteil.

![Nach der Umkehr erhöht die Rangfolge den Fehler in den ersten beiden Gruppen. Ab Gruppe 97–144 sinkt er unter den bisherigen Wert.](offset-order.svg)

Hier kehrten sich alle Beziehungen um. Jedes Balkenpaar umfasst 2.304 Vorhersagen. Blau zeigt die [bisherige Schätzung](src/OpposedLoad.cs), Grün berücksichtigt auch die [Rangfolge](src/OffsetOrder.cs). Das Modell lernte weiter. Bei 35 Vorhersagen fehlte die nötige Grundlage. Die bisherige Schätzung zählte in diesen Fällen für beide Verfahren.

Für jedes der sechs Bedürfnisse mitteln wir die Vergleiche mit den anderen fünf. Unter einer Differenz von 0,04 zwischen quadrierten Werten sinkt der Beitrag des Paares linear bis auf null bei Gleichstand. Eine zentrierte Ridge-Regression pro Reiz (Strafparameter 0,02) schätzt den Restfehler als Anteil des möglichen Ausgleichs, gewichtet mit dessen quadrierter Obergrenze. Pro Evidenzeinheit bleiben 97 % der Vorgeschichte erhalten. Nur frühere Fehlerpaare bestimmen das Gewicht der Korrektur. Eine [unabhängige QR-Rechnung](tests/OffsetOrderChecks.cs) bestätigte 319 Vorhersagen mit einer Abweichung unter 4 × 10⁻¹⁵. Dieser Sitzungsspeicher versorgt die [Anzeige](src/CareReading.cs) und wählt keine Handlungen aus.

[Alex übertrug relative Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) in der Forschung zu *The Alex Studies*. Das regte den Wechsel der Werte an. Bei [Staren](https://doi.org/10.1016/j.anbehav.2004.12.009) beeinflusste Hunger beim Lernen die spätere Präferenz. Keine der Studien prüfte diese Rangfolge von Bedürfnissen. Die Gleichungen sind Modellannahmen. Die Ergebnisse erlauben keinen Schluss auf Gefühle eines Vogels.

## Vor dem vierten Laut

Im [vorigen Vergleich](#zwei-rufe-vor-dem-nächsten) erleichterten markierte Gruppengrenzen die Aufgabe erheblich. Was passiert ohne Markierungen, wenn die zeitlichen Abstände erhalten bleiben?

Die [Auswertung](src/CallSpacing.cs) vergleicht die letzten beiden Abstände zwischen den Einsätzen. A und B haben unterschiedliche Tempi, aber dieselbe relative Änderung. Bei C bleiben die Abstände gleich. Die Fragezeichen haben keinen Zeitstempel. Der vierte Laut hat noch nicht begonnen.

![Drei bekannte Einsätze liefern zwei Abstände. Der Kontrast beträgt bei A und B minus ein Drittel und bei C null.](call-spacing.svg)

In [64 durchgehenden Folgen je Bedingung](tests/CallSpacingStudy.cs) erhielt das Modell künstliche Spektren zunächst in den Bändern 2–6 und dann in den Bändern 7–11. Jede Zeile erfasst alle 9.216 Laute im zweiten Bereich. Der Fehler ist die über drei Abschnitte gemittelte Totalvariationsdistanz. Kleinere Werte sind besser. Beide Spalten verwenden dieselben Laute.

| Abstände | Nur Spektrum | Mit Zeitinformation |
|---|---:|---:|
| A wiederholt | 0,656 | 0,534 |
| Wechsel von A zu B | 0,656 | 0,534 |
| A mit bis zu 30 % Abweichung je Abstand | 0,656 | 0,570 |
| C wiederholt | 0,656 | 0,656 |
| Langer Abstand an zufälliger Stelle | 0,656 | 0,656 |
| A mit zusätzlicher Spitze je Messfenster | 0,520 | 0,491 |

**Das Zeitmuster konnte täuschen.** Wir verschoben den langen Abstand vom Anfang der Dreiergruppe vor den dritten Laut. Beim ersten Gruppenende im neuen Bereich stieg der mittlere Fehler mit Zeitinformation von 0,649 auf 0,864. Über alle 48 Enden je Folge sank er von 0,549 auf 0,381. Bei unabhängigen Bändern half die Zeitinformation nur in 20 von 64 Folgen.

Für jede eingehende Bandverschiebung lernt das Modell, wie der zeitliche Kontrast und sein Quadrat die Verteilung der nächsten Verschiebung vorhersagen. Es zentriert beide Größen je Verschiebung und behält bei jedem gültigen Lernschritt 95 % des vorherigen Gewichts. Die Ridge-Parameter sind 0,1 und 0,1 × 4/15. Frühere Fehler bestimmen das Gewicht der Korrektur. [Prüfungen](tests/CallSpacingChecks.cs) rekonstruierten 39 Prognosen durch QR-Zerlegung. Änderungen am nächsten Einsatz, an der Zustellgeschwindigkeit, der Lautdauer und der Zahl der Lesevorgänge ließen die geprüfte Prognose unverändert.

[Alex’ Übertragung relativer Größe](https://pubmed.ncbi.nlm.nih.gov/1935007/) aus der Forschung zu *The Alex Studies* regte den Bereichswechsel an. Bei [Wellensittichen und Zebrafinken](https://www.frontiersin.org/journals/psychology/articles/10.3389/fpsyg.2016.00730/full) erschwerten Tempoänderungen die Unterscheidung. Die gleichen Kontraste folgen hier aus der Formel. Sie belegen kein Rhythmusempfinden eines Graupapageis. Die [Anzeige](src/CareReading.cs) kann den Fehler zeigen. Das Sitzungsgedächtnis steuert keine Reaktion.

## Zwei Rufe vor dem nächsten

Ein Laut verschiebt sich um ein Frequenzband nach oben. Hilft das bei der Vorhersage des nächsten Lauts? **Das Ergebnis hing stark davon ab, ob die Simulation die Grenzen zwischen den Gruppen vorgab.**

In [64 Durchläufen je Bedingung](tests/CallShiftStudy.cs) bestand jeder künstliche Laut aus drei Abschnitten. In jedem Abschnitt wanderte das stärkste Band einen Schritt aufwärts oder abwärts und dann einen weiteren Schritt in dieselbe Richtung. Das Modell lernte an 64 Dreiergruppen in den Bändern 2–6. Für die folgenden 48 Gruppen wechselten wir in die Bänder 7–11. Das Lernen ging nach jeder gültigen Vorhersage weiter.

![Ohne Gruppengrenzen stieg der Fehler an denselben Enden bei einer Spitze von 0,049 auf 0,549 und bei einer zusätzlichen Spitze von 0,387 auf 0,486.](call-shift.svg)

Linien verbinden benachbarte Laute, die das Modell verknüpfen konnte. Volle Kreise markieren die gewerteten Laute. **A** setzt den unmittelbaren Kontext zwischen den Gruppen zurück. **B** behält den durchgehenden Strom und wertet dieselben 3.072 Enden aus. **C** wertet alle 9.216 Laute darin aus. In der zweiten Spalte kommt je Messfenster eine schwächere Spitze in einem zufälligen anderen Band hinzu. Der Fehler ist die über die drei Abschnitte gemittelte Totalvariationsdistanz zwischen 0 und 1.

**Was trug der frühere Laut bei?** Mit zusätzlichen Spitzen und allen Lauten betrug der Fehler 0,537 mit dem [letzten Laut](src/CallTransition.cs), 0,533 mit zusammengefassten Verschiebungen und 0,520 mit beiden Lauten. Bei unabhängigen Bändern in getrennten Gruppen stieg er leicht von 0,817 auf 0,823.

Das [neue Gedächtnis](src/CallShift.cs) lernt, welche Bandverschiebungen aufeinander folgen. Für jedes Drittel gewichtet es einen Pfad durch drei Bänder mit dem Produkt ihrer drei Energieanteile. Jede Gruppe liefert eine Einheit pro Drittel. Außerhalb des Messbereichs greift die allgemeinere Schätzung. Zwei aus früheren Fehlern gelernte Gewichte vergleichen zunächst bedingte mit zusammengefassten Verschiebungen und dann diese Mischung mit der bisherigen Prognose. Je gewerteter Dreiergruppe bleiben 95 % des vorherigen Gewichts erhalten. Für beide Übergänge muss die Vorhersage spätestens beim Einsatz des nächsten Lauts vorliegen.

[Prüfungen](tests/CallShiftChecks.cs) rekonstruierten 39 Prognosen und prüften verspätete Daten an beiden Übergängen. Die [Anzeige](src/CareReading.cs) kann den letzten Fehler zeigen. Das Sitzungsgedächtnis speichert keine Aufnahmen und steuert keine Reaktion.

[Alex’ Übertragung relativer Größe](https://pubmed.ncbi.nlm.nih.gov/1935007/) aus der Forschung zu *The Alex Studies* regte den Bereichswechsel an. [Giret und Kollegen](https://pubmed.ncbi.nlm.nih.gov/21361465/) untersuchten akustische Merkmale von Graupapageienrufen. Bei [Staren](https://pubmed.ncbi.nlm.nih.gov/21911217/) hing die Wiedererkennung nach einer Tonhöhenänderung von der Art des Lauts ab. Die Bandverschiebungen sind eine Modellannahme. Die künstlichen Spektren belegen weder Tonhöhenwahrnehmung noch Verständnis.

## Die Diagonale hinter dem Streifen

Zwei blaue Stücke liegen in einer Linie, getrennt durch einen grauen Streifen. Sie haben weder eine Zeile noch eine Spalte gemeinsam. Könnten sie zu derselben Form gehören?

![A zeigt 232 blaue Felder. Bei B bleiben 124 sichtbar. Die Schraffur in C kennzeichnet 108 mögliche, verdeckte Positionen.](form-diagonal.svg)

In [diesem Beispiel mit 28 × 28 Feldern](tests/FormDiagonalChecks.cs) zeigt **A** die gelernte Silhouette, **B** die neue Ansicht und **C** eine mögliche Fortsetzung. Zwei getrennte Stücke könnten genau dieselbe Ansicht ergeben. Keines der schraffierten Felder gelangt in den Speicher.

Die [Geometrieprüfung](src/FormGap.cs) verfolgt jetzt auch beide Diagonalen. Sie verlangt zwei sichtbare Messpunkte an jedem Ende. Eine durchgehende Vordergrundfläche muss mehr als 1 % näher sein als alle vier Messpunkte. Die zweite Schätzung verbindet diese Strecken mit den waagerechten und senkrechten und zählt jede Position nur einmal. Die verdeckte Fläche darf höchstens so groß sein wie die sichtbare. Farbinformationen stammen nur von sichtbaren Teilen.

Beide Schätzungen werden [mit früheren Ansichten verglichen](src/FormMemory.cs). Widerspruch oder Mehrdeutigkeit verhindern den Vorschlag. Übereinstimmung zählt einmal. Weiterhin gelten zwei bestätigte Begegnungen, ein Abstand unter 0,1275 und ein Vorsprung von mindestens 0,035. Aus der vermuteten Fortsetzung lernt das Modell nichts.

**[Was die zusätzliche Richtung bringt](tests/FormDiagonalStudy.cs)**

Jede Zeile umfasst 1.024 synthetische Vergleiche. Die Spalten zählen getrennte Ergebnisse. Nur die letzte Spalte ist neu.

| Verdeckte Ansicht | Direkter Treffer | Möglichkeit über Zeilen oder Spalten | Zusätzliche Möglichkeiten über Diagonalen |
|---|---:|---:|---:|
| [Frühere Flächenserie](tests/FormBandChecks.cs) | 740 | 108 | 72 |
| Gespiegelte Fläche | 85 | 0 | 0 |
| Wellenband | 815 | 55 | 61 |
| Gespiegeltes Band | 0 | 0 | 0 |
| Andere Kontur | 109 | 0 | 0 |
| Gleiche Steigung, umgekehrte Krümmung | 551 | 3 | 33 |

**Eine Grenze des Verfahrens.** Die 33 zusätzlichen Vorschläge in der letzten Zeile betreffen unterschiedliche Silhouetten. Alle 33 galten bereits ohne Abdeckung als Treffer. Bei einem verdeckten Wellenband reichten die Daten für keinen Vergleich. Die [Speicherprüfung](tests/FormDiagonalChecks.cs) ergab mit und ohne vermutete Fortsetzung identische gespeicherte Daten.

Die Forschung zu *The Alex Studies* regt dazu an, Sichtbares und Erschlossenes zu trennen. Bei der [Objektpermanenz eines Graupapageis](https://pubmed.ncbi.nlm.nih.gov/9090138/) ging es um das Verfolgen verborgener Gegenstände. [Junge Küken](https://pubmed.ncbi.nlm.nih.gov/8532500/) sahen teilweise verdeckte Gegenstände. Die Diagonalregel ist eine Modellannahme. Die getrennte Rechnung griff weder in die laufende Sitzung noch in die Handlungswahl ein.

## Wenn sich eine Zuordnung ändert

Im künstlichen Beispiel sinkt die Müdigkeit, während das Stresssignal steigt. In der Summe der quadrierten Werte heben sich die Änderungen auf. Auf einen Reiz, bei dem der Ausgleich früher groß war, folgt jetzt ein kleiner Ausgleich. Kann das Modell diese Erwartung ändern und die anderen Zuordnungen behalten?

**Nur eine Zuordnung änderte sich.** Der [Beobachter](src/OpposedLoad.cs) gab jüngeren Erfahrungen für diesen Reiz im Mittel **50,7 %** Gewicht, für die vier übrigen **0,34 %**. Der mittlere quadratische Fehler fiel beim veränderten Reiz von 0,14342 auf 0,10452. Bei den übrigen stieg er leicht von 0,006051 auf 0,006052. Das Modell erhielt keinen Hinweis auf den Wechsel.

Der [Vergleich](tests/OffsetSwitchStudy.cs) umfasste 48 synthetische Durchläufe je Bedingung. Die fünf Reize erschienen in jedem Block in zufälliger Reihenfolge. Nach 1.200 Beobachtungen wechselte die Verteilung auf die sechs Bedürfnisse. Wir bewerteten die nächsten 500 Vorhersagen jeweils vor dem Lernen. Die Quadratsumme blieb bei drei, die Gewichte lagen zwischen 0,06 und 0,22. Kleine Fehler sind besser.

| Bedingung | Bisherige Schätzung | Kurzer Verlauf | Kombination |
|---|---:|---:|---:|
| Stabile Zuordnungen | 0,006121 | 0,006232 | 0,006122 |
| Reihenfolge umgekehrt | 0,082953 | 0,041296 | 0,060274 |
| Ein Reiz verändert | 0,033525 | 0,019401 | 0,025744 |
| Nur ein Block umgekehrt | 0,009781 | 0,009947 | 0,009782 |
| Unabhängige Reize | 0,103993 | 0,106211 | 0,104006 |

![Nach der Umkehr verbessert die Kombination die bisherige Schätzung in allen fünf Blöcken. Der kurze Verlauf hat hier den geringsten Fehler.](offset-switch.svg)

**Der Preis der Vorsicht.** Nach einer dauerhaften Umkehr verbesserte die Kombination die bisherige Schätzung in allen 48 Durchläufen. Der kurze Verlauf passte sich schneller an. Bei unabhängigen Reizen erhöhte sein durchgängiger Einsatz den Fehler. Dort schnitt die gemeinsame Schätzung ohne Unterscheidung der Reize mit 0,103430 am besten ab.

Je Einheit an Evidenz bleiben 85 % des kurzen und 97 % des längeren Verlaufs erhalten. Die kurze Schätzung erhält eine zusätzliche Beobachtung mit der bisherigen Vorhersage beim aktuellen Spielraum. Ihr Gewicht ist der positive Anteil eingesparten quadratischen Fehlers, multipliziert mit dem Mittelwert der Einsparungen geteilt durch deren quadratisches Mittel. So zählen einzelne große Gewinne weniger. Die [Anzeige](src/CareReading.cs) zeigt das Gewicht und die Wurzel der mittleren quadratischen Fehler. Eine [unabhängige Rechnung](tests/OffsetSwitchChecks.cs) bestätigte 546 Vorhersagen mit weniger als 3 × 10⁻¹⁵ Abweichung. Wiederholte Meldungen bei 40 statt 4 Hz änderten weder die gesamte Korrektur noch den Speicherstand.

[Alex’ Übertragung relativer Größen](https://pubmed.ncbi.nlm.nih.gov/1935007/) aus der Forschung zu *The Alex Studies* regte den Wechsel der Anordnung an. [Keas](https://pubmed.ncbi.nlm.nih.gov/34110523/) erlebten Umkehrungen in einer Wahlaufgabe. [Messungen am Kortex von Affen](https://pubmed.ncbi.nlm.nih.gov/21317906/) zeigten verschiedene Zeitskalen für frühere Belohnungen. Die Raten hier sind Modellannahmen. Der Sitzungsspeicher schätzt Änderungen simulierter Bedürfnisse, ohne Gefühle festzustellen oder Handlungen zu steuern.

## Welcher Ton folgt

Ein Laut steigt über drei Frequenzbänder an. Ein anderer durchläuft dieselben Bänder in umgekehrter Reihenfolge. Hilft dieser Unterschied, den *nächsten* Laut vorherzusagen, wenn das mittlere Band neu ist?

In [64 synthetischen Durchläufen je Bedingung](tests/CallTransitionStudy.cs) wechselte das mittlere Band nach 64 Paaren. Beim ersten neuen Paar mit unveränderter Zuordnung betrug der mittlere Fehler **0,200** mit gelernter Gewichtung der Reihenfolge und **0,502** beim Mitteln der drei Eingangsabschnitte. Bei unabhängigen Folgetönen lagen die Werte über alle 48 weiteren Paare bei **0,499** und **0,498**. Je kleiner der Wert, desto ähnlicher die Spektren. Wir messen den Totalvariationsabstand zwischen Vorhersage und Beobachtung für jedes Drittel der stimmhaften Abschnitte und bilden den Mittelwert.

**Was geschieht, wenn sich die Zuordnung umkehrt?** In den ersten beiden Blöcken schadet die alte Erwartung. Erstmals liegt der mittlere Fehler im Block 17–24 unter dem der Vergleichsrechnung. Jeder Punkt umfasst 512 Vorhersagen. Das Modell lernt nach jedem Paar weiter.

![Nach dem Wechsel fällt der mittlere Fehler mit gelernter Gewichtung von 0,706 auf 0,262. Die Vergleichsrechnung bleibt nahe 0,50.](call-transition.svg)

Der [Sitzungsspeicher](src/CallTransition.cs) vergleicht zwei Vorhersagen für den nächsten geeigneten tonalen Laut mit zwölf Frequenzbändern je Drittel. Das Mischgewicht ergibt sich aus früheren Fehlern. Pro Paar behalten ältere Beobachtungen 95 % ihres Gewichts. Die Vorhersage muss laut Geräteuhr bei Beginn des nächsten Lauts vorliegen. Eine Pause über acht Sekunden oder ein Wechsel des visuellen Kontexts unterbricht die Folge. Die [Kontrollen](tests/CallTransitionChecks.cs) berechneten 63 Vorhersagen aus der gesamten Vorgeschichte erneut. Die [Anzeige](src/CareReading.cs) zeigt die jüngsten Fehler bis zu acht Sekunden lang. Dieser Teil speichert keine Tonaufnahmen und erteilt keine Handlungsbefehle.

[Kapitel 15 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/21) gab den Anstoß zum akustischen Vergleich. [Giret und Kollegen](https://pubmed.ncbi.nlm.nih.gov/21361465/) untersuchten die automatische Klassifikation von Graupapageienlauten. [Cazala und Kollegen](https://pubmed.ncbi.nlm.nih.gov/31147525/) maßen bei Zebrafinken, wie Nervenzellen auf die lokale Silbenfolge reagieren. Zeiten, Bänder und Gewichte sind Modellannahmen. Die Rechnung klärt weder die Herkunft eines Lauts noch die Erwartung eines lebenden Graupapageis.

## Wenn derselbe Reiz wiederkehrt

Fünf Geräusche wechseln sich ab. Nach einem davon sinkt oft die Müdigkeit, während das Stresssignal steigt. In der Summe können sich die Änderungen aufheben. Kann der [Beobachter](src/OpposedLoad.cs) vorhersagen, wie viel sich ausgleicht, selbst wenn der Zusammenhang mit dem einzelnen Geräusch unsicher ist?

**Eine unerreichbare Schwelle.** Jede Beobachtung erhält das Gewicht 0,1. Bisher gingen bei jeder Beobachtung 3 % der früheren Evidenz verloren. Vor der Wiederkehr desselben Reizes blieb sein Gewicht stets unter 0,1 × 0,97⁴ / (1 − 0,97⁵) ≈ 0,63. Das Minimum liegt bei 1. Jetzt bleibt bei [Gewicht c](src/ReliefHistory.cs) der Anteil 0,97ᶜ erhalten. Nur der passende Reiz gewinnt Gewicht hinzu. Bei konstantem Spielraum für Veränderungen entsteht die [erste Prognose](tests/OpposedCreditChecks.cs) bei Beobachtung 326. Ab Beobachtung 651 reichen die früheren Prognosen für einen Fehlervergleich.

**Was passiert, wenn sich der Zusammenhang umkehrt?** Wir verfolgen die quadratischen Fehler der allgemeinen und der reizspezifischen Schätzung auch mit dem Faktor 0,85ᶜ. Schneidet die reizspezifische Schätzung zuletzt schlechter ab, multiplizieren wir ihren erlernten Anteil mit dem Verhältnis des allgemeinen zum reizspezifischen Fehler. Nur vor dem Ergebnis abgegebene Prognosen zählen.

![Nach der Umkehr hilft die Information über den Reiz ab dem dritten Block von 100 Beobachtungen.](opposed-credit.svg)

In der [synthetischen Studie](tests/OpposedCreditStudy.cs) blieb die Summe der quadrierten Belastungen bei drei, während die beteiligten Komponenten wechselten. Jeder der 32 Durchläufe umfasste 1.000 Beobachtungen und anschließend 500 bewertete Prognosen. Bei Gewicht 0,1 konnte die [vorige Version](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/58ac054abf9fd229245ff84de09f81dce1412c26/jako-juli/jako/src/OpposedLoad.cs) keine davon bewerten. Kleinere mittlere quadratische Fehler sind besser.

| Zusammenhang | Allgemein | Mit Reiz |
|---|---:|---:|
| Stabil | 0,10479 | 0,00612 |
| Umgekehrt | 0,10464 | 0,10749 |
| Unabhängig | 0,10454 | 0,10495 |

Über alle 500 Beobachtungen blieb nach der Umkehr ein Nachteil. Ohne Korrektur anhand der jüngsten Fehler stieg der Fehler auf 0,11833. Bei Gewicht 0,2 passte sich die alte Version insgesamt schneller an (0,02225 gegenüber 0,06230). Eine Teilung in 2, 10 oder 37 Abschnitte änderte die vier Grundschätzungen in 594 Vergleichen um weniger als 5 × 10⁻¹⁴. Zusätzliche Zwischenprognosen können den Fehlerverlauf verändern.

[Alex’ Vergleiche](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) aus der Forschung zu *The Alex Studies* regten dazu an, bei gleicher Beziehung einzelne Merkmale zu variieren. [Messungen an Affen](https://pmc.ncbi.nlm.nih.gov/articles/PMC3079398/) zeigen mehrere Zeitskalen für frühere Belohnungen. Beide Faktoren sind Modellannahmen. Der Beobachter schätzt Veränderungen simulierter Bedürfnisse. Er diagnostiziert keine Gefühle und wählt keine Handlungen aus. Die laufende Sitzung blieb unverändert.

## Das Spiegelpaar im zweiten Vergleich

Bei [Paar C](#die-richtung-einer-silhouette) stimmten bisher alle acht Umrisswerte überein. Linke und rechte Hälfte gleichen sich aus. Auch die abwechselnd gezählten Spalten halten sich die Waage. Was passiert, wenn wir die Spalten **oberhalb und unterhalb der Mitte** vergleichen?

![Die beiden gespiegelten Umrisse in C. Der erste ergibt 0,25 für X und 0,75 für Y, der zweite 0,75 und 0,25. Nur belegte Felder zählen.](shape-bands.svg)

Bei **X** wechselt das Vorzeichen von Spalte zu Spalte und kehrt sich in der unteren Hälfte um. Bei **Y** wechselt es von Zeile zu Zeile und kehrt sich rechts um. Nur die belegte Fläche zählt. Im ersten X-Bild tragen zwei Felder positiv und sechs negativ bei. Das ergibt ½ + (2 − 6)/16 = ¼. Mit den [zwei zusätzlichen Messungen](src/FormOutline.cs) steigt der Abstand des Paars von null auf 0,707. Die Grenze bleibt bei 0,255.

**[Wie weit das Ergebnis trägt](tests/FormBandChecks.cs)**

Für die Wahl der Richtungen nutzten wir den [4 × 4-Katalog](tests/FormOutlineStudy.cs). Alle 11.873 bisher verwechselten Paare unterschiedlicher Umrisse lassen sich darin jetzt trennen. Alle 76.304 Varianten mit einem fehlenden Feld und unverändertem Außenrahmen passten weiterhin zum Original. Für eine getrennte Prüfung ließen wir 1.024 neue asymmetrische Formen auf einem 8 × 8-Raster wachsen, jeweils um ein Nachbarfeld. Jedem Vergleich gingen zwei bestätigte Begegnungen voraus.

| Übereinstimmungen mit dem Original | [Acht Messungen](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7ecc33467e4a5c347231df4c6032abbd2efd7eca/jako-juli/jako/src/FormOutline.cs) | Zehn Messungen |
|---|---:|---:|
| Original von 32 auf 23 Pixel verkleinert | 1.024 | 1.024 |
| Waagerecht gespiegelt | 245 | 129 |
| Original hinter einem zwei Spalten breiten Streifen | 750 | 740 |
| Spiegelbild hinter demselben Streifen | 174 | 85 |
| Verdecktes Original einschließlich möglicher Treffer | 860 | 848 |

Die zusätzlichen Werte trennten 116 weitere Spiegelbilder. Bei verdeckten Originalen gingen zugleich zehn direkte Treffer verloren. Auch unter Einbezug [möglicher Treffer](#hinter-dem-streifen) blieben zwölf zuvor zugeordnete Ansichten ohne Treffer. Eine spiegelverkehrte Ansicht kann denselben Gegenstand zeigen. Hier messen wir die Empfindlichkeit gegenüber dem Erscheinungsbild.

[Ältere Einträge](src/FormMemory.cs) erhalten die beiden Werte erst bei einer neuen bestätigten Begegnung. Erneutes Zeichnen zählt nicht. Stimmen gleichzeitige Ansichten im alten Umriss überein, widersprechen sich aber in den neuen Messungen, aktualisiert sich nur der gemeinsame Anteil. Eine vermutete Fortsetzung hinter einem Streifen gelangt nie ins Gedächtnis. Die zwei Werte enthalten weder Bild noch Objektnamen.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) und [Pepperbergs Arbeit mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) gaben den Anstoß zur Prüfung an unbekannten Kombinationen. [Lohmann und Kollegen](https://pubmed.ncbi.nlm.nih.gov/3365942/) untersuchten Spiegelung und Orientierung bei Tauben. Die Messverfahren sind technische Annahmen. Die Prüfung mit künstlichen Szenen ließ die laufende Sitzung und die Handlungswahl unverändert.

## Zwei Rufe im gleichen Abstand

In einem Zimmer mit zwei Vögeln passt ein Laut gleich gut zu zwei erlernten Mustern. Kann die Rundung im Rechner einer Erinnerung eine zusätzliche Stimme geben?

In **3.520 von 5.120 gezielt konstruierten Gleichständen** verstärkte die [bisherige Fassung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/57899c38a4411bc28fd2ed9202813f3a72d3994a/jako-juli/jako/src/PeerRecognition.cs#L145-L185) eine der beiden Spuren. Mit der neuen Rechnung blieben beide in allen 5.120 Fällen unverändert. Wie häufig solche Gleichstände in einem Zimmer vorkommen, ist offen.

![In einem Drittel des Rufs verengt sich A von vier auf drei Bänder, B verbreitert sich von vier auf sechs. Beide haben am Ende den Abstand 0,3125 zu Q.](call-shares.svg)

**[Wie die zusätzliche Stimme entstand](src/PeerRecognition.cs#L145-L201)**

Jeder Ruf hat drei aufeinanderfolgende Spektren. Die Grafik zeigt acht der zwölf Bänder eines Spektrums. A und B beginnen mit je vier gleich starken Bändern. Die nächste Begegnung trägt ein Viertel zum neuen Gedächtnisbild bei. Nach der Rundung ergeben drei Bänder zusammen 255 und sechs Bänder 252. Beim direkten Mischen der Zahlen bekam die Beobachtung mit sechs Bändern weniger Gewicht. Dadurch schien B etwas näher an Q zu liegen.

Jako lernt jetzt den **Anteil jedes Bandes** im jeweiligen Drittel. Dieselbe Größe nutzt er beim Vergleich. Betragen die Summen der gespeicherten und neuen Werte `a` und `b`, erfordert der gewünschte Anteil `g` einen Schritt von `g·a / ((1−g)·b + g·a)` auf den Zahlenwerten. Im Beispiel überlappen sich beide Muster mit Q zu 11/16. Ein kleinerer Abstand bedeutet eine bessere Übereinstimmung. Bei Gleichstand greift die bisherige Regel und lässt beide Spuren unverändert.

| Künstlicher Vergleich | Vorher | Jetzt |
|---|---:|---:|
| [Gleichstände](tests/CallMixStudy.cs) mit einer zusätzlichen Stimme | 3.520 / 5.120 | 0 / 5.120 |
| Ein Band in einem Drittel abgeschwächt. Nur die nähere Spur erhält eine Stimme | 30.720 / 30.720 | 30.720 / 30.720 |
| [Gleichstand zwischen Besuch und Raum](tests/CallMixHistory.cs) mit scheinbarem Vorteil für den Besuch über 10⁻¹⁴ | 440 / 1.280 | 0 / 1.280 |

Der frühere Vorteil für den Besuch blieb unter 0,00088. Die zusätzliche Stimme konnte länger nachwirken. Wir variierten die Frequenzlage sowie die Reihenfolge der Aktualisierungen und der gespeicherten Muster. In einer getrennten Prüfung verglichen wir 512 künstliche Verläufe mit je 32 Beobachtungen mit jeweils fünf neuen Spektren. Gegenüber einer direkten Rechnung mit Anteilen sank der größte Abstandsfehler von 0,0005104 auf unter 3 × 10⁻¹⁶. Auch 180 Teilschritte über 45 Sekunden mit erneutem Laden in der Mitte erhielten die Anteile. Alte Schätzungen bleiben bis zur nächsten neuen Beobachtung erhalten.

[Kapitel 15 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/21) gab den Anstoß zum akustischen Vergleich. [Giret und Kollegen](https://pubmed.ncbi.nlm.nih.gov/21361465/) klassifizierten Graupapageienlaute am Rechner. [Versuche mit Wellensittichen](https://pubmed.ncbi.nlm.nih.gov/4075778/) untersuchten spektrale und zeitliche Hinweise. Drei Spektren und ihre Lerngewichte sind Modellannahmen. Wir verwendeten keine Aufnahmen. Ob Jako Juli erkennt, bleibt offen. Verhaltensregeln und laufende Sitzung blieben unverändert.

## Wenn ein anderer Hinweis zählt

Auf ein Geräusch folgte im Modell mehr Entlastung, wenn der Hunger den Durst überwog. Was passiert, wenn stattdessen Müdigkeit und Schlafdruck aussagekräftiger werden? In diesem künstlichen Beispiel wechselte **das informative Paar von Bedürfnissen**. Die Prognose erhielt weder den Zeitpunkt noch die Identität des neuen Paares.

![Sechs Gruppen mit je 32 Prognosen nach dem Wechsel. Bei geringem Gewicht werden die grünen Balken erst später kürzer. Bei vollem Gewicht sind sie zuerst kürzer und in den letzten vier Gruppen geringfügig länger.](relief-switch.svg)

**[Den Wechsel ablesen](tests/ReliefResidualChecks.cs)**

A (blau) ist die [bisherige Schätzung](#wenn-kleine-beiträge-sich-summieren). B (grün) kann zusätzlich aus jüngeren Fehlern lernen. Die Balken zeigen mittlere quadratische Fehler, multipliziert mit 1.000. Kleinere Werte sind besser. Jede Gruppe umfasst 32 Ergebnisse aus jedem von 64 Verläufen. Der Wechsel erfolgte nach 260 bis 380 Begegnungen.

Bei Gewicht 0,1 war der mittlere Fehler der ersten 32 Prognosen gleich. Über die letzten 32 sank er von 0,008095 auf 0,005126. Bei vollem Gewicht kam der Vorteil früh und klang wieder ab. Über alle 192 Ergebnisse verbesserte B die Prognose in **64 von 64** Verläufen bei geringem und **63 von 64** bei vollem Gewicht. Wurde schon nach 48 schwachen Beobachtungen wieder das alte Paar wichtig, stimmten die Fehler auf acht Nachkommastellen überein.

**[Wenn derselbe Hinweis das Vorzeichen wechselt](tests/ReliefCreditChecks.cs)**

Wir wiederholten die frühere Umkehraufgabe mit zwei neuen Startwerten, 4791356 und 9270441. Jede Zeile mittelt über 128 Verläufe mit je 320 anfänglichen Ergebnissen und 192 anschließenden Prognosen. Bei jeder Umkehr verringerte B den mittleren quadratischen Fehler in allen 128 Verläufen der jeweiligen Zeile. Bei vollem Gewicht stieg der Fehler leicht, wenn der Zusammenhang stabil blieb oder fehlte.

| Zusammenhang | Gewicht vorher → nachher | A | B |
|---|---:|---:|---:|
| Umkehr | 0,1 → 0,1 | 0,012535 | 0,009583 |
| Umkehr | 0,1 → 1 | 0,006808 | 0,006081 |
| Umkehr | 1 → 0,1 | 0,012464 | 0,010010 |
| Umkehr | 1 → 1 | 0,007073 | 0,006205 |
| Stabil | 1 → 1 | 0,005260 | 0,005268 |
| Keiner | 1 → 1 | 0,004130 | 0,004138 |

**[Wie neue Erfahrungen Gewicht erhalten](src/ReliefComposition.cs)**

Jeder Sinneskanal speichert [sechs zusätzliche Koeffizienten](src/ReliefResidual.cs). Sie lernen aus dem Teil der Verteilung, der nach Berücksichtigung der Gesamtlast und der vorigen Entlastung übrig bleibt. Beide Prognosen stehen vor der Messung fest. Das Gewicht der schnelleren Schätzung minimiert den bisherigen paarweisen Fehler mit einem Zuschlag für ihren Einsatz. Den Faktor drei wählten wir in Vorversuchen, um Schwankungen durch Rauschen zu begrenzen. Das Gewicht kann auf null sinken. Die [Anzeige](src/CareReading.cs) dient nur der Beobachtung. Laufende Sitzung, gespeichertes Gedächtnis und Entscheidungen blieben unverändert.

Die Aufteilung eines festen Lernschritts in 37 Teile veränderte die Koeffizienten um weniger als 7 × 10⁻¹⁵. Eine unabhängige numerische Integration stimmte in 768 Vergleichen bis auf 7 × 10⁻⁹ überein. Bei den [neuen Kombinationen](tests/ReliefCompositionStudy.cs) blieb die Trefferzahl bei 190 von 192 Paaren.

[Alex’ Vergleich unbekannter Paare](https://pubmed.ncbi.nlm.nih.gov/16812572/) gab den Anstoß zur Übertragungsprüfung. [Versuche mit Tauben](https://pubmed.ncbi.nlm.nih.gov/26886221/) untersuchten den Zeitpunkt wechselnder Verstärkung. [Messungen im Kortex von Affen](https://www.nature.com/articles/nn.2752) ergaben verschiedene Zeitskalen für frühere Belohnungen. Die Gleichungen und Raten sind technische Festlegungen. Wie sich Entlastung bei Graupapageien entwickelt, bleibt offen.

## Wenn kleine Beiträge sich summieren

Vielleicht folgt auf dasselbe Geräusch nur dann Entlastung, wenn ein bestimmtes Bedürfnis besonders stark ist. Kann das Modell diesen Zusammenhang aus vielen schwachen Hinweisen lernen? Hatte jedes Ergebnis das Gewicht 0,1, erreichte der [Vergleich der sechs Bedürfnisse](src/ReliefComposition.cs) bisher **nie** das erforderliche Mindestgewicht, auch bei beliebig vielen aussagekräftigen Beispielen.

![Verbleibendes Gewicht M über der Anzahl n paarweiser Vergleiche. Die frühere Kurve nähert sich zwei Dritteln. Die neue erreicht nach 66 Vergleichen 4,386.](relief-credit.svg)

Jedes bestätigte Ergebnis verringerte das Gewicht der früheren Vergleiche um 15 %. Kam jedes Mal 0,1 hinzu, lag die Obergrenze bei 0,1 / 0,15 und damit unter der erforderlichen 1. Nun lassen zehn Beobachtungen mit Gewicht 0,1 die früheren Belege genauso stark altern wie eine mit vollem Gewicht. In der abgebildeten lückenlosen Reihe erreicht das Gesamtgewicht nach zehn Vergleichen den Wert 1. Die zweite Bedingung von sechs effektiven Beobachtungen ist nach **66** Vergleichen erfüllt. Der geschätzte Beitrag kann weiterhin null bleiben.

**[Gewinne und Verluste](tests/ReliefCreditChecks.cs)**

Wir veränderten die Verteilung zwischen zwei Bedürfnissen und die Gesamtlast. Jede Zeile umfasst 64 künstliche Verläufe mit je 320 anfänglichen Ergebnissen und 192 anschließenden Prognosen. Jede Prognose wurde vor der Aktualisierung bewertet. Die Tabelle zeigt mittlere quadratische Fehler für die letzten 192 Ergebnisse mit dem Startwert 7842169. Die [frühere Version](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/c300ab7544fd8e0ffc2c2cfbaa9161c03f2b8743/jako-juli/jako/src/ReliefComposition.cs) erhielt dieselben Beobachtungen. Kleinere Werte sind besser.

| Zusammenhang mit der Verteilung | Gewicht vorher → nachher | Bisher | Neu |
|---|---:|---:|---:|
| Stabil | 0,1 → 0,1 | 0,011618 | 0,004187 |
| Keiner | 0,1 → 0,1 | 0,004105 | 0,003991 |
| Umgekehrt | 0,1 → 0,1 | 0,011625 | 0,012440 |
| Umgekehrt | 0,1 → 1 | 0,006203 | 0,006795 |
| Umgekehrt | 1 → 0,1 | 0,012131 | 0,012354 |

Bei stabilem Zusammenhang half das längere Gedächtnis. **Bei allen drei Umkehrungen stieg der Fehler.** Blieb das Gewicht bei 0,1, sank der mittlere Anteil der Verteilung nach der Umkehr auf 6,8 %. Der Fehler betrug über die ersten 32 Prognosen 0,018275 und über die letzten 32 noch 0,011595. Beim früheren [Vergleich neuer Kombinationen](#gleiche-belastung-bei-unterschiedlichen-bedürfnissen) ordnete diese Version 190 von 192 Paaren richtig.

**[Was als Erfahrung zählt](src/ReliefHistory.cs)**

Die [sensorische Spur](src/SensoryCircuit.cs) gewichtet die Zuordnung nach Auffälligkeit und zeitlichem Abstand. Bei Gewicht c und Erhaltungsfaktor r bleibt vom bisherigen Gewicht der Anteil rᶜ. Hinzu kommt (1 − rᶜ) / (1 − r). Für das zweite Moment gilt dieselbe Rechnung mit r². Pro Einheit bleiben 0,97 für die Anpassung, 0,85 für die Vergleichsfehler und 0,98 für die Abweichung vom anfänglichen Vertrauen. Diese Werte sind Modellannahmen.

Die Aufteilung identischer Eingaben in 2, 10 oder 100 Teile erhielt den Zeitpunkt der ersten Prognose. In 219 Vergleichen wichen die vier Grundschätzungen um weniger als 3 × 10⁻¹⁵ ab. Zwischenprognosen können den späteren Fehlerverlauf beeinflussen. Wiederholte Bilder liefern keine neuen Ergebnisse. Eine [unabhängige Rechnung](tests/ReliefCompositionChecks.cs) bestätigte 436 Prognosen bis auf 4 × 10⁻¹⁴. Die Prognose im Sitzungsspeicher dient allein der Beobachtung.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) und [Alex’ unbekannte Paare](https://pubmed.ncbi.nlm.nih.gov/16812572/) gaben den Anstoß zum Vergleich neuer Kombinationen. [Umkehrlernen bei Tauben](https://pubmed.ncbi.nlm.nih.gov/32212774/) lieferte die Vergleichsfrage zum Fehler nach einer Änderung. Beide Aufgaben lassen offen, wie Graupapageien Entlastung erleben.

## Hinter dem Streifen

Liegt hinter dem grauen Streifen ein blaues Quadrat? Alle drei Szenen ergeben dasselbe Farbbild. Die unteren Skizzen zeigen die Tiefe entlang der Bildbreite. Kleine Werte liegen näher. In B sieht man den Streifen **durch** die Lücke. In A und C liegt er davor. Selbst die sichtbaren Tiefenwerte und Flächengruppen sind in A und C identisch. Dabei liegt in A ein Quadrat, in C liegen zwei getrennte Teile. Der [Vergleich](tests/FormGapChecks.cs) prüft jedes Pixel.

![Oben drei gleiche Ansichten. Unten verdeckt der Streifen bei 0,4 in A die Mitte des Quadrats und liegt in C vor einer Lücke. In B liegt er bei 0,8 hinter den blauen Teilen.](shape-gap.svg)

**Wann ein Fragezeichen erscheint**

Die [Berechnung](src/FormGap.cs) sucht in Zeilen und Spalten nach zwei sichtbaren Enden derselben Flächengruppe. Alle Pixel dazwischen müssen zu einer einzigen anderen 3D-Gruppe gehören und mehr als 1 % näher liegen als beide Enden. Kreuzungen zählen einmal. Die Schätzung bleibt im sichtbaren Begrenzungsrahmen und darf höchstens die Hälfte der resultierenden Fläche ergänzen. Farbe und Kontrast stammen vollständig von den sichtbaren Teilen.

Der [vorläufige Vergleich](src/FormMemory.cs) entfällt bei einem direkten Treffer, einer mehrdeutigen Zuordnung oder einer möglichen Farbverschiebung. Die Silhouette muss bei zwei bestätigten Begegnungen erfasst worden sein. Der Abstand muss unter 0,1275 liegen, der Vorsprung vor der Konkurrenz mindestens 0,035 betragen. Das sind technische Festlegungen. Die [Anzeige](src/CareReading.cs) zählt Möglichkeiten getrennt. Nur sichtbare Teile können eine neue Gedächtnisspur bilden. Beim zweiten Durchlauf ohne Schätzung blieben gelernte Merkmale und Besuchszahlen identisch.

**[Der breite Streifen im zweiten Durchlauf](tests/FormOutlineStudy.cs)**

Wir wiederholten den [vorigen Vergleich](#die-richtung-einer-silhouette) mit einer näheren Fläche in den fehlenden Spalten. Jede Zeile umfasst 1.024 neue Formen. Beim Spiegeln blieb der Streifen an Ort und Stelle.

| Raster | Direkt | Zusätzlich möglich | Frühere Verluste, jetzt möglich | Spiegelbild direkt | Spiegelbild möglich |
|---|---:|---:|---:|---:|---:|
| 5 × 5 | 474 | 138 | — | 91 | 0 |
| 7 × 7 | 496 | 363 | 12 / 29 | 59 | 7 |
| 9 × 9 | 916 | 94 | 82 / 94 | 173 | 2 |

Alle 1.886 direkten Treffer blieben erhalten. Die 595 zusätzlichen Möglichkeiten umfassten 94 der 123 zuvor verlorenen Treffer. Alle neun zusätzlichen Vorschläge bei Spiegelbildern betrafen Formen, deren Spiegelbild schon ohne Abdeckung als vertraut galt. C zeigt, warum selbst ein starker Hinweis täuschen kann.

In [Pepperbergs und Nakayamas Studie mit Griffin](https://www.ocf.berkeley.edu/~knakayama/wp-content/uploads/2019/03/186PepperbergNakayama.pdf#page=7) übertrug ein Graupapagei die an 3D-Objekten erlernten Formbezeichnungen auf teilweise verdeckte Zeichnungen. Hier liefert die Grafikengine Tiefe und Gruppierung. Das Modell vergleicht Ansichten, ohne Formen zu benennen. Ein Kamerabild allein liefert diesen Tiefenhinweis nicht. Laufende Sitzung und Handlungsauswahl blieben unverändert.

## Die Richtung einer Silhouette

Bei A stimmen Farbe, Breite, Höhe und Fläche überein. Sogar die mittleren Abstände zu den beiden Mittellinien sind gleich. Das bisherige Gedächtnis stufte das gespiegelte L als vertraut ein. Jetzt lassen sich die beiden Ansichten getrennt lernen.

![Drei Silhouettenpaare. A trennt sich bei 0,559. Die versetzte Kerbe in B liegt mit 0,250 knapp unter der Grenze von 0,255. Bei C bleiben alle Messwerte gleich.](visible-shapes.svg)

**[Was die Fläche beiträgt](src/FormOutline.cs)**

Acht Zahlen beschreiben, wo die sichtbare Fläche ihr umschließendes Rechteck ausfüllt. Wir vergleichen links mit rechts, oben mit unten und verschiedene Kombinationen der inneren und äußeren Viertel. Die Rechnung nutzt die bereits für den [Farbkontrast](src/FormContrast.cs) gemessenen Flächen. Eine Lücke liefert keine Farbe, kann jedoch die sichtbare Form ändern. Es zählt der größere Abstand aus Formvergleich und bisheriger Messung. Eine [Verschiebung der Farben](src/FormOffsets.cs) innerhalb derselben Kontur kann eine andere Silhouette nicht erklären.

**[Welche Ansichten vertraut bleiben](tests/FormOutlineStudy.cs)**

Wir erfassten 7.943 zusammenhängende Formen, die alle vier Seiten eines 4 × 4-Feldes berühren. Von den 64.771 Paaren mit gleichen früheren Formmaßen passten zuvor alle zusammen, jetzt noch **11.873**. Bei 59 Paaren bleiben sogar die neuen Werte identisch, wie in C. Dieser Katalog diente zur Entwicklung der Messung. Alle 7.943 Originale blieben an einer anderen Stelle bei 13 und 20 statt 12 Pixeln Breite vertraut. Gleiches galt für alle 76.304 Fälle mit einer verdeckten Kachel bei unverändertem Begrenzungsrahmen.

Danach zeichneten wir pro Zeile 1.024 asymmetrische Formen mit einem senkrechten Steg und wechselnden Breiten. Jeder Vergleich folgt auf zwei bestätigte Begegnungen. Die Zahlen geben direkte Übereinstimmungen mit dem Original an.

| Neues Raster | Spiegelung, bisher → neu | Neue Größe, neu | Eine Spalte verdeckt, neu | Bis zu zwei Spalten verdeckt, bisher → neu |
|---|---:|---:|---:|---:|
| 5 × 5 | 1.024 → 247 | 1.024 | 1.024 | 474 → 474 |
| 7 × 7 | 1.024 → 266 | 1.024 | 1.024 | 525 → 496 |
| 9 × 9 | 1.024 → 278 | 1.024 | 1.024 | 1.010 → 916 |

Bei breiterer Abdeckung gingen 123 frühere Treffer verloren. Das Modell kann eine Aussparung in der Form und eine Verdeckung nicht immer unterscheiden. [Eine frühere Gedächtnisspur](src/FormMemory.cs) erhält die neuen Werte erst bei einer weiteren bestätigten Begegnung. Passen zwei unvereinbare Konturen zur selben alten Spur, bleiben ihre Formwerte bei dieser Aktualisierung außen vor. [Unabhängige Flächenrechnungen](tests/FormOutlineChecks.cs) stimmten bei allen 1.536 Werten überein. Die Spur speichert weder Maske noch Bild oder Objektname.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) und [Pepperbergs Vergleiche mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten dazu an, bei gleicher Farbe die Form zu verändern. [Lohmann und Kollegen](https://pubmed.ncbi.nlm.nih.gov/3365942/) untersuchten die Unterscheidung von Spiegelbildern bei Tauben. Raster und Grenzwerte sind technische Festlegungen. Gemessen wird die Vertrautheit einer gerenderten Ansicht. Das belegt weder Objektidentität noch ein Verständnis von Spiegelung. Die laufende Sitzung und die Handlungswahl blieben unverändert.

## Wenn ein vertrautes Muster an Aussagekraft verliert

Angenommen, nach einem Laut ließ die Belastung früher besonders bei starkem Durst nach. Wie viel zählt diese Erfahrung noch, wenn der Laut bei Durst inzwischen genauso wenig vorhersagt wie nach einem anstrengenden Flug? Das [Sitzungsmodell](src/ReliefComposition.cs) kann den Beitrag der sechs einzelnen Bedürfnisse zur nächsten Schätzung verringern. Die gelernte Beziehung bleibt dabei erhalten.

**Eine unerwartete Beobachtung.** Drei Kopien erhielten dieselbe künstliche Vorgeschichte und dasselbe überraschende Ergebnis. Bei Beobachtungsgewichten von 0,01, 0,5 und 1 erhielt die Verteilung der Bedürfnisse in der **nächsten** Prognose Gewichte von 0,871, 0,579 und 0,221. [Die bereits abgegebene Prognose blieb unverändert](tests/ReliefCompositionChecks.cs).

**[Verlauf](tests/ReliefCompositionStudy.cs)**

Nach 192 anfänglichen Begegnungen messen wir den mittleren quadratischen Fehler über 128 weitere. Jede Zeile umfasst 64 künstliche Durchläufe mit dem neuen Startwert 3519741. Die erste Zahlenspalte lässt die Verteilung außer Acht. Die zweite verwendet die bisherige Gewichtung bei denselben Beobachtungen. Kleinere Werte sind besser.

| Zusammenhang mit Entlastung | Ohne Verteilung | Bisher | Neu |
|---|---:|---:|---:|
| Stabil | 0,019699 | 0,006605 | 0,006433 |
| Ein Viertel der Stärke | 0,005774 | 0,005522 | 0,005367 |
| Verschwindet | 0,004901 | 0,005162 | 0,005128 |
| Kehrt nach 32 Begegnungen zurück | 0,016127 | 0,007734 | 0,007585 |
| Kehrt sich um | 0,019848 | 0,012350 | 0,012369 |

Als der Zusammenhang verschwand, schlug die neue Gewichtung die alte in 41 Durchläufen. Im Mittel war es weiterhin besser, die Verteilung wegzulassen. Bei Rückkehr des Zusammenhangs gewann die neue Gewichtung 49 Mal gegen die alte. Bei Umkehr sank der Fehler in den ersten 16 Begegnungen von 0,023072 auf 0,022772, stieg aber über alle 128 leicht an. Bei der [ersten neuen Kombination](#gleiche-belastung-bei-unterschiedlichen-bedürfnissen) sank die Zahl der richtigen Reihenfolgen von 190 auf 189 von 192, der mittlere quadratische Fehler von 0,000533 auf 0,000424.

**Wie sich das Gewicht ändert.** Jeder Sinneskanal vergleicht zwei vorher festgehaltene Prognosen. Die Differenz der Fehlerquadrate geteilt durch den doppelten gleitenden Mittelwert der jeweils kleineren Fehlerquadrate ändert die logarithmierten Chancen um höchstens das Vierfache des Beobachtungsgewichts. Beim ersten Paar dient das größere Fehlerquadrat als Maßstab. Jeder Schritt führt den Wert um 2 % zum Ausgangspunkt 1/8 zurück. Der darüberliegende Anteil am verbleibenden Bereich multipliziert den Mittelwert aus bisherigem Gewicht und voller Korrektur. Die bisherigen Kriterien für Stichprobengröße und Abstand gelten weiter. Diese Parameter stammen aus technischen Vorversuchen. Eine [unabhängige Nachrechnung](tests/ReliefCompositionChecks.cs) wich bei 436 Prognosen um weniger als 5 × 10⁻¹⁴ ab.

[Pepperbergs Arbeit mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) regte die Prüfung neuer Kombinationen an. Eine [Studie zum Umlernen bei Tauben](https://pubmed.ncbi.nlm.nih.gov/32212774/) dient als Vergleich für Fehler bei einem Wechsel. Keine der Studien hat diese Gewichte bei Graupapageien gemessen. Die Schätzung erscheint nur im Beobachtungsfenster. Laufende Sitzung und Handlungswahl blieben unberührt.

## Gleiche Belastung bei unterschiedlichen Bedürfnissen

Ein ruhiger Nachmittag mit wenig Wasser und ein anstrengender Flug könnten im Modell dieselbe Gesamtbelastung ergeben. Würde derselbe Laut in beiden Fällen dieselbe Entlastung vorhersagen? Das neue [Sitzungsgedächtnis](src/ReliefComposition.cs) lernt, ob die sechs Anteile an der Summe zusätzliche Information liefern. Ihr Gewicht kann auf null fallen.

**[Die erste unbekannte Kombination](tests/ReliefCompositionStudy.cs)**

Wir fassten die sechs quadrierten Werte zu drei Paaren zusammen. Während 192 künstlicher Begegnungen wich jeweils nur ein Paar von der Gleichverteilung ab. Dann änderten sich erstmals zwei Paare gleichzeitig. Zwei Kopien jeder Vorgeschichte erhielten entgegengesetzte Verteilungen bei gleicher Summe und gleichem vorherigem Ergebnis. Beide Prognosen standen vor dem neuen Ergebnis fest.

Bei **192 Paaren** stimmte die vorhergesagte Reihenfolge 190 Mal. In 186 Paaren sank der mittlere quadratische Fehler. Das alte Modell gab beiden Varianten jeweils denselben Wert. Der mittlere quadratische Fehler sank von 0,005760 auf 0,000533. **Vertauschten wir die Ergebnisse** bei unveränderten Prognosen, stieg er auf 0,017635. Die Lerndaten enthielten Zufallsrauschen. Für den ersten Vergleich verwendeten wir die zugrunde liegende Regel ohne neues Rauschen.

**[Wenn der Zusammenhang wechselt](tests/ReliefCompositionStudy.cs)**

Jede Zeile umfasst 64 neue Durchläufe mit 192 anfänglichen und 128 späteren Begegnungen. Die späteren Werte enthalten weiteres Lernen und den Rückgriff auf das bisherige Modell. Kleinere mittlere quadratische Fehler sind besser.

| Spätere Begegnungen | Bisheriges Modell | Volle Korrektur | Gelerntes Gewicht |
|---|---:|---:|---:|
| Stabiler Zusammenhang | 0,019927 | 0,005844 | 0,006843 |
| Neue Kombinationen | 0,015028 | 0,005679 | 0,006551 |
| Umkehrung | 0,019670 | 0,013679 | 0,012214 |
| Wegfall | 0,004969 | 0,007156 | 0,005181 |
| Durchgehend unabhängig | 0,004902 | 0,005137 | 0,004901 |

Nach der Umkehr schadete die Gewichtung zunächst. Bei den ersten 16 Begegnungen lag der Fehler um 0,003696 höher als beim bisherigen Modell. Nach dem Wegfall des Zusammenhangs schnitt sie in nur 5 von 64 Durchläufen besser ab. Ihr mittleres Gewicht sank in dieser Phase auf 0,059.

**[Was die Anzeige vergleicht](src/CareReading.cs)**

[Entlastung](src/ReliefHistory.cs) ist der hyperbolische Tangens der Abnahme der Summe der Quadrate. Jeder Sinneskanal lernt getrennt. Wir rechnen lineare und quadratische Beiträge von Anfangsbelastung und vorheriger Entlastung samt Wechselwirkung heraus. Für die verbleibenden Unterschiede verwenden wir eine Ridge-Regression mit 0,0001 als Strafparameter. Bei fester oder quadratisch durch die Gesamtlast bestimmter Aufteilung gab es keinen Vergleich. Auch bei einem regularisierten quadratischen Abstand über 25 entfällt er.

Bei jeder geeigneten Aktualisierung bleiben 97 % des bisherigen Gewichts in der Schätzung und 85 % im Fehlervergleich erhalten. Nach sechs effektiven Prognosepaaren wählt das Modell ein Gewicht zwischen null und eins. Es minimiert den mittleren quadratischen Fehler zuzüglich des vierfachen Produkts aus Gewicht und Basisfehler geteilt durch die effektive Anzahl. Beide Varianten beachten die möglichen Grenzen der Entlastung. Die Werte sind technische Annahmen aus Vorversuchen. Die Anzeige zeigt die vorab festgelegte Prognose und frühere Fehler als Wurzel des mittleren Fehlerquadrats. [Unabhängige Rechnungen](tests/ReliefCompositionChecks.cs) bestätigten 437 Prognosen mit Abweichungen unter 4 × 10⁻¹⁴. [Wiederholungen](tests/ReliefHistoryChecks.cs) mit 4 und 40 Hz ergaben dieselben Bewertungen und denselben gespeicherten Zustand.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) und [Pepperbergs Arbeit mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten den Vergleich unbekannter Kombinationen an. [Pompilio und Kacelnik](https://doi.org/10.1016/j.anbehav.2004.12.009) untersuchten Hunger beim Lernen von Staren. Daraus folgen weder diese Gewichte noch ein subjektives Erleben von Entlastung. Der Vergleich beeinflusst keine Entscheidung. Die laufende Sitzung blieb unverändert.

## Wenn die Ecken die Farbe wechseln

Bei [Paar D](colour-centres.svg) tauschen Ecken und Mitte ihre Farben mit den übrigen Flächen. Farbanteile, Schwerpunkte und zweite Momente bleiben gleich. Bei gesättigtem Rot und Blau kann das Modell jetzt [beide Muster getrennt lernen](tests/FormSpreadChecks.cs).

**[Wie weit das reicht](tests/FormContrastStudy.cs)**

Wir zeichneten alle 4 × 4 Muster mit acht roten und acht blauen Feldern auf 8 × 8 Pixeln. Nach den Farbmomenten ergaben die 12.870 Muster 8.663 Gruppen. Innerhalb jeder Gruppe verglichen wir jedes unterschiedliche Paar einmal. Als Kontrolle verschoben wir jedes Original um einen Pixel in vier Richtungen. Die Randfarbe füllte die frei werdenden Stellen innerhalb desselben Umrisses.

| Synthetische Abfrage | Direkte Treffer vorher | Mit lokalem Kontrast |
|---|---:|---:|
| Verschiedene Muster mit gleichen Momenten | 7.263 / 7.263 | 2.276 / 7.263 |
| Original um einen Pixel verschoben | 50.960 / 51.480 | 50.960 / 51.480 |
| Paar D mit wechselnden Farben | 4.096 / 4.096 | 2.288 / 4.096 |
| Paar D vertauscht und verschoben | 4.096 / 4.096 | 3.390 / 4.096 |
| Original D mit leichtem Farbstich | 3.975 / 4.096 | 3.975 / 4.096 |
| Zufällige Schwarzweißmuster verschoben | 3.977 / 4.096 | 3.977 / 4.096 |

Bei der ersten Verschiebungskontrolle kamen in beiden Versionen 512 mögliche Treffer hinzu. Acht Fälle blieben ohne Treffer. Der Katalog diente zur Wahl der Gewichtung. Eine frühe Fassung gewichtete lokale Unterschiede zu stark und behielt bei dieser Kontrolle nur 40.608 direkte Treffer. Die Zahlen stammen aus der Entwicklung. Ein feineres Muster mit gleichen Farbanteilen in jedem kleinen Feld [täuscht das Modell weiterhin](tests/FormContrastChecks.cs).

**[Was ins Gedächtnis gelangt](src/FormContrast.cs)**

In jedem Viertel vergleichen wir den Farbunterschied zwischen links und rechts oben mit dem unten. So entstehen zwölf vorzeichenbehaftete RGB-Werte, kodiert zwischen null und eins. Eine gemeinsame Änderung aller Kanäle zählt einmal. Der quadratische Abstand erhält das Gewicht 0,05. [Der größere Abstand zählt](src/FormSignal.cs), damit derselbe Unterschied auf zwei Skalen nur einmal eingeht. Beide [unabhängigen Schätzungen der Verschiebung](src/FormOffsets.cs) müssen auch zum lokalen Kontrast passen. Die direkte Flächenrechnung stimmte bei 3.840 Werten bis auf weniger als 10⁻¹² überein. Ist weniger als die Hälfte eines Feldes sichtbar, fehlt die neue Messung. [Eine ältere Spur](src/FormMemory.cs) erhält sie erst nach einer weiteren bestätigten Begegnung. Die Spur enthält weder ein Bild noch eine Identitätsangabe.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) und [Pepperbergs Vergleichsaufgabe mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) regen dazu an, unbekannte Paare zu prüfen. [Cavoto und Cook](https://pubmed.ncbi.nlm.nih.gov/11199512/) untersuchten lokale und globale Buchstaben bei vier Tauben. Raster und Gewichte sind technische Annahmen. Die Vergleiche belegen weder Sehschwellen eines Graupapageis noch ein Verständnis von Gleichheit. Laufende Sitzung und Entscheidungsregeln blieben unverändert.

## Wenn die Reihenfolge nicht mehr hilft

Angenommen, nach einer Wiederholung steigt oft der simulierte Stress. Dann verschwindet dieser Zusammenhang. Wie lange verlässt sich das Modell noch darauf? In den ersten 16 Begegnungen danach machte die neue Schätzung **größere Fehler** als die bisherige. Über die gesamte zweite Phase schnitt sie in **52 von 64** künstlichen Durchläufen besser ab. Im Mittel war es in diesem Fall am besten, die Reihenfolge ganz wegzulassen.

Eine Wiederholung bedeutet, dass zweimal dasselbe innere Signal stärker war, entweder das Klangmuster oder die Neuheit eines Wortes. Die [bisherige Schätzung](src/StressTransferHistory.cs) nutzt ähnliche Zeitabstände, wenn für den genauen Abstand zu wenige Daten vorliegen. Jetzt messen wir, wie viel die Abweichung von der Schätzung ohne Reihenfolge gebracht hat. Der [Faktor](src/StressOrderScale.cs) liegt zwischen null und 1,25. Er kann die Korrektur nicht umkehren. Nach dem Verlust des Zusammenhangs lag er bei 6.356 von 11.463 geeigneten Vergleichen bei null. Das Modell hält innerhalb einer Sitzung Zusammenfassungen mit abnehmendem Gewicht vor. Ein Faktor von null löscht den früheren Zusammenhang nicht.

**[Wie die Berechnung lernt](src/StressOrder.cs)**

Für jeden Sinneskanal und Stärkebereich führen wir zwei getrennte Verläufe, je nachdem, welches Signal überwiegt. Für das aktuell stärkere Signal müssen sechs effektive Beispiele und eine messbare Korrektur vorliegen. Erst dann fließt die andere Seite mit einem Viertel des Gewichts in die Schätzung ein. Nach jedem bestätigten Paar bleiben 97 % des bisherigen Gewichts. Die Anpassung minimiert den quadratischen Fehler und bestraft das Quadrat des Faktors mit einem Viertel der bisherigen gewichteten Fehlerquadratsumme geteilt durch die effektive Stichprobengröße. Diese Wahl beruht auf Vorversuchen. Gleiche Gewichte hatten die Schätzung verschlechtert, wenn der Zusammenhang nur bei überwiegender Wortneuheit entfiel.

Die [Anzeige](src/CareReading.cs) nennt eine Prognose für die Änderung von Messung vier zu fünf, die bereits bei Messung zwei feststeht. Die drei Fehlerwerte sind Wurzeln der mittleren quadratischen Fehler aus denselben früheren Fällen mit demselben stärkeren Signal. Das aktuelle Ergebnis zählt nicht mit. Die [unabhängige Nachrechnung](tests/StressOrderScaleChecks.cs) prüfte 686 Schätzungen und 657 Dreifachvergleiche mit Abweichungen unter 3 × 10⁻¹⁵. Die Prognose steuert weder Stress noch Handlungen.

**[Neue künstliche Folgen](tests/StressOrderScaleStudy.cs)**

Jeder Lauf umfasste 384 anfängliche und 192 spätere Begegnungen. Anfangs folgte auf eine Wiederholung meist ein Anstieg (Wahrscheinlichkeit 0,8), auf einen Wechsel seltener (0,2). Beim Wegfall des Zusammenhangs lagen beide Wahrscheinlichkeiten bei 0,5. Jede Zeile enthält alle 12.288 späteren Prognosen, auch wenn nur die bisherige Schätzung vorlag. Angegeben ist der mittlere quadratische Fehler in Einheiten von 10⁻⁸. Kleinere Werte sind besser.

| Spätere Begegnungen | Ohne Reihenfolge | Bisher | Kalibriert | Verbessert von 64 Läufen |
|---|---:|---:|---:|---:|
| Zusammenhang stabil | 5,408 | 3,976 | 3,925 | 52 |
| Zusammenhang umgekehrt | 5,418 | 4,785 | 4,721 | 59 |
| Zusammenhang verschwunden | 5,425 | 5,554 | 5,509 | 52 |
| Durchweg unabhängig | 5,421 | 5,453 | 5,436 | 44 |
| Andere Richtung ab 20 s | 5,405 | 4,507 | 4,446 | 54 |
| Verlust bei stärkerem Wortneuheitssignal | 5,415 | 4,754 | 4,744 | 37 |
| Verlust bei stärkerem Klangmustersignal | 5,417 | 4,776 | 4,765 | 35 |
| Gerade zu ungeraden Abständen | 5,408 | 3,749 | 3,751 | 28 |
| Wechsel der Abstände und Umkehr | 5,418 | 4,820 | 4,745 | 61 |

Bei stabilem Zusammenhang verschlechterte der Wechsel auf ungerade Zeitabstände das Gesamtergebnis leicht. Betrachtet man nur das erste Auftreten jedes neuen Abstands, sank der Fehler über 768 Prognosen von 3,880 auf 3,849. Wenn der Abstand oder die Stärke bei einem gegebenen Abstand die Reihenfolge festlegte, blieb der Faktor in beiden Kontrollen aus.

[Alex’ Übertragung relativer Größe](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte die Prüfung neuer Zeitabstände an. [Zwei andere Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29656091/) lösten Umkehraufgaben. Die [Daten von Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) betreffen Hormonabbauprodukte. Die Zusammenhänge der Hörsignale und alle genannten Konstanten sind Modellannahmen.

## Ein Streifen in der Mitte

Lies jede Spalte von oben nach unten. Die Hälfte jedes Quadrats ist goldgelb. Der Schwerpunkt dieser Farbe bleibt gleich, selbst wenn der Streifen in zwei Teile zerfällt. Bisher erschienen alle vertauschten Muster in A–C vertraut. Mit dem neuen Vergleich waren es noch **600 von 6.144**.

![Oben und unten tauschen die Farben. A und B vertauschen Mitte und Rand, C die Diagonalen, D die Ecken und die Mitte mit den übrigen Flächen.](colour-centres.svg)

**[Vergleiche mit künstlichen Mustern](tests/FormSpreadChecks.cs)**

Jeder Versuch bestand aus zwei früheren Begegnungen mit einer Fläche von 8 × 8 Pixeln und einer weiteren Ansicht. Jede Zeile umfasst 2.048 neue Farbpaare. Die Grafik zeigt die Anordnungen. In der letzten Spalte blieb das Muster gleich, Rot und Blau änderten sich um jeweils vier Stufen in entgegengesetzte Richtungen. Beide Versionen ergaben hier dieselben Anzahlen.

| Anordnung | Vertauscht, bisher | Vertauscht, jetzt | Gleiches Muster mit Farbstich |
|---|---:|---:|---:|
| A · links und rechts | 2.048 | 176 | 1.996 |
| B · oben und unten | 2.048 | 176 | 1.981 |
| C · Diagonalen | 2.048 | 248 | 1.973 |

Keine Vertauschung galt als mögliche Verschiebung. **D täuschte das damalige Modell**, selbst mit gesättigtem Rot und Blau. Jede Zeile und Spalte enthält gleich viel von beiden Farben. Das Muster ist an beiden Achsen spiegelsymmetrisch. Alle drei neuen Messwerte heben sich auf. Die Identität bleibt damit offen. [Lokaler Kontrast](#wenn-die-ecken-die-farbe-wechseln) liefert zusätzliche Hinweise innerhalb jedes Viertels.

[Die neuen Messwerte](src/FormSpread.cs) erfassen für 13 Farbsignale den Zusammenhang mit x², y² und xy auf den sichtbaren Pixeln. Die Koordinaten reichen von −1 bis 1. Der größere der beiden Abstände zählt. Die neue Messung reagiert stärker auf Kanten und erhält deshalb die halbe Amplitude. [Die beiden Schätzungen einer Verschiebung](src/FormOffsets.cs) stammen weiterhin aus Farbanteilen und Positionen. Beide müssen auch zur Verteilung passen. Die [direkte Nachrechnung](tests/FormOffsetChecks.cs) ergab bei 39.936 Änderungen auf unregelmäßigen Flächen Abweichungen unter 10⁻¹². [Ältere Erinnerungen](src/FormMemory.cs) erhalten die 39 Zahlen erst bei einer neuen bestätigten Begegnung. Diese Spur enthält weder Bilder noch Handlungen.

[Alex verglich](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) Farbe, Form und Material. Die [Messungen zur Orientierung bei Tauben](https://pubmed.ncbi.nlm.nih.gov/20463233/) stammen von einer anderen Art. Formeln und Gewichte sind technische Annahmen. Die Zahlen stammen aus einem getrennten Programmlauf. Die laufenden Vögel blieben unberührt.

## Wenn eine Wiederholung etwas anderes ankündigt

Zunächst stieg der simulierte Stress meist nach einer Wiederholung. Später kündigte ein Wechsel des stärkeren Hörsignals den Anstieg an. In **allen 40 neuen Durchläufen** verringerte die kurze Erinnerung an bestätigte Ergebnisse den mittleren quadratischen Fehler nach dieser Umkehr. Verschwand der Zusammenhang einfach, stieg der Fehler im Mittel leicht.

**[Was sich durch Erfahrung ändert](src/StressTransferHistory.cs).** Die beiden Eingänge stehen für Klangmuster und Wortneuheit. Bei einer Wiederholung war zweimal derselbe Eingang stärker. Der [bisherige Vergleich der Zeitabstände](src/StressOrderTransfer.cs) schätzt anhand beider Signalstärken, wie unerwartet die Wiederholung oder der Wechsel ist. Diese Abweichung bleibt jetzt auch erhalten, wenn sich ältere Ergebnisse gegenseitig aufheben. Wir messen, wie sie mit dem Fehler der Vorhersage ohne das vorangehende Signal zusammenhängt. Beide Vorzeichen sind möglich. Eine Schätzung für den genauen Zeitabstand behält Vorrang.

Die kurze Erinnerung behält pro geeignetem Vergleich 80 % des Gewichts. Sie braucht beide Reihenfolgen, Streuung und sechs effektive Beispiele. Zur Stabilisierung der Steigung addieren wir 0,25 zur Summe der quadrierten Abweichungen. Ein zweiter Vergleich behält 97 % des Gewichts und lernt aus paarweisen Fehlern, wie stark die jüngste Schätzung zählen soll. Der Strafterm beträgt das Sechsfache des bisherigen mittleren quadratischen Fehlers der etablierten Vorhersage. Das sind technische Festlegungen. Die [Anzeige](src/CareReading.cs) zeigt das Gewicht und beide bisherigen Fehler an denselben Beispielen. Beim zweiten Messwert steht die Vorhersage für die Änderung vom vierten zum fünften Wert fest. Sie steuert weder Stress noch Aufmerksamkeit oder Verhalten.

**[Neue synthetische Folgen](tests/StressTransferHistoryStudy.cs).** Nach dem Vergleich mehrerer Gewichtungen nutzten wir neue Zufallsfolgen für die Tabelle. Je Bedingung gab es 40 Durchläufe mit 384 anfänglichen und 192 weiteren Begegnungen. Jede Zeile umfasst alle 7.680 späteren Vorhersagen. Bei unzureichender Grundlage blieb die bisherige Schätzung bestehen. Angegeben ist der mittlere quadratische Fehler in Einheiten von 10⁻⁸. Die Abstände lagen zwischen 8 und 32 Sekunden. Im ersten Fall folgte ein Anstieg mit Wahrscheinlichkeit 0,8 auf eine Wiederholung und mit 0,2 auf einen Wechsel.

| Spätere Begegnungen | Bisher | Mit jüngeren Erfahrungen |
|---|---:|---:|
| Gleicher Zusammenhang | 3,918 | 3,881 |
| Zusammenhang umgekehrt | 5,467 | 4,727 |
| Umkehr und Wechsel von geraden zu ungeraden Abständen | 5,657 | 4,753 |
| Zusammenhang verschwunden | 5,506 | 5,507 |
| Gegensätzliche Zusammenhänge unter und ab 20 s | 4,486 | 4,493 |
| Durchgehend unabhängige Ergebnisse | 5,407 | 5,409 |

Bei der jeweils ersten Begegnung mit einem ungeraden Abstand blieb der Fehler nach der Umkehr mit 7,451 gegenüber bisher 7,970 hoch. Bei stabilem Zusammenhang verschlechterten sich diese 480 ersten Begegnungen von 3,782 auf 3,801. Eine [unabhängige Nachrechnung](tests/StressTransferHistoryChecks.cs) reproduzierte 442 Schätzungen einschließlich 428 paarweiser Vergleiche mit Abweichungen unter 6 × 10⁻¹².

[Alex’ Übertragung relativer Größe](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte die neuen Beispiele an. [Umkehrlernen bei zwei anderen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29656091/) betraf die Farbwahl. [Stressforschung an Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) erfasste Hormonabbauprodukte. Keine dieser Arbeiten belegt einen Zusammenhang zwischen wiederholten Lauten und Stress bei Graupapageien.

## Wenn der letzte Streifen verschwindet

Im [ersten Vergleich](#ein-streifen-auf-der-anderen-seite) gingen 888 von 4.096 direkten Treffern verloren, als die Streifen innerhalb eines Quadrats um ein Pixel verrutschten. Könnten dieselben Farben den Unterschied erklären? [FormOffsets](src/FormOffsets.cs) erfasst die Beiträge an den Rändern der sichtbaren Fläche, auch an Lücken. Die Rechnung verschiebt die Farben gedanklich um höchstens ein Pixel nach oben, unten, links oder rechts. An einer neu freiliegenden Stelle bleibt die sichtbare Randfarbe erhalten. Verdeckte Farben gehen nicht ein.

**Zwei Prüfungen derselben Ansicht.** Farbmittelwerte und räumliche Momente liefern je eine Schätzung. Jede muss den Fehler der jeweils anderen Messgrößen verringern. Das [Formgedächtnis](src/FormMemory.cs) prüft dies nur außerhalb des direkten Trefferradius. Es verlangt einen Restabstand unter 0,19125, mindestens 0,035 Vorsprung vor dem nächsten Kandidaten und zwei frühere Begegnungen mit räumlichen Farbdaten. Enge Entscheidungen bleiben offen. Die [Beobachtungsansicht](src/CareReading.cs) zählt mögliche Treffer getrennt. Eine Vermutung erhöht weder den Besuchszähler noch verändert sie eine gespeicherte Ansicht. Die neue Ansicht kann aus eigenen Begegnungen gelernt werden.

**[Zwei Streifenfelder](tests/FormOffsetStudy.cs).** Jede Zeile umfasst 2.048 synthetische Quadrate mit zwei Paletten, vier möglichen Richtungen und variabler Trennlinie. Der Farbstich verändert Rot und Blau gegenläufig um vier Stufen. Die ursprüngliche Breite des letzten Streifens bestimmt, ob ein Teil sichtbar bleibt.

| Nach einem Pixel Versatz | Direkt | Möglich | Offen |
|---|---:|---:|---:|
| Ein Pixel des Streifens bleibt | 2.030 | 18 | 0 |
| Ein Pixel bleibt, mit Farbstich | 1.752 | 248 | 48 |
| Streifen verschwunden | 1.776 | 2 | 270 |
| Streifen verschwunden, mit Farbstich | 1.234 | 8 | 806 |

Die [Neuberechnung von 19.968 Koeffizienten mit verschobenen Pixeln](tests/FormOffsetChecks.cs) ergab eine maximale absolute Abweichung unter 7 × 10⁻¹⁶. Im [ersten Datensatz](tests/GradedFormStudy.cs) waren alle 888 verfehlten Verschiebungen mögliche Treffer. Die umgekehrte Reihenfolge und der vollständige Austausch der Farben brachten keine zusätzlichen Treffer. Das Umfärben eines einzelnen Streifens ohne Bewegung ergab einen möglichen Treffer. Ähnlichkeit allein belegt weder Bewegung noch Identität.

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) gaben den Anstoß, Farbe und Form getrennt zu prüfen. [Versuche mit vier Tauben und Zeichnungen](https://pubmed.ncbi.nlm.nih.gov/9438964/) bieten einen eigenen Vergleich für umgestellte oder entfernte Teile. Modell und Schwellenwerte sind technische Annahmen. Die Prüfungen liefen getrennt von der laufenden Sitzung und ohne Eingriff in die Verhaltenswahl.

## Ein Streifen auf der anderen Seite

Eine graue Fläche wechselte auf jedem RGB-Kanal von 127 auf 128. Die [bisherige Einteilung](src/Flock.cs) ordnete damit alle Pixel einer anderen Gruppe zu. Vier Streifen in umgekehrter Reihenfolge ergaben dagegen genau dasselbe Histogramm. Im [neuen Formgedächtnis](src/FormMemory.cs) können benachbarte Farben gemeinsam einen Kanal anregen. Zu jedem Erscheinungsbild bleibt auch grob erhalten, wo seine Farben am stärksten waren.

**[Was von der Fläche bleibt](src/EyeSurfaces.cs).** Sichtbare Pixel tragen zu überlappenden Helligkeits- und Farbtonkanälen bei. Der Farbkreis schließt sich bei Rot. Zwischen 16,5 und 40,5 Stufen Abstand vom kleinsten zum größten RGB-Wert geht das Gewicht allmählich von Helligkeit zu Farbton über. Der sichtbare Teil der Fläche liefert den Mittelpunkt für beide Achsen. Die [zusätzliche Spur](src/FormSignal.cs) enthält zehn mittlere Antworten und 26 räumliche Momente, je zwei pro Antwort und pro RGB-Komponente. Sie speichert keine Bilder. Das bisherige Profil bleibt lesbar. Ein gespeichertes Muster erhält die neue Spur erst nach einer weiteren bestätigten Begegnung. Das erneute Zeichnen derselben Aufnahme zählt keinen Besuch hinzu.

**[Erster Blick nach zwei Besuchen](tests/GradedFormStudy.cs).** Beide Modelle lernten dasselbe Quadrat mit vier gleich breiten Streifen. Die Tabelle zählt, wie oft die nächste Ansicht in einer zweiten Reihe von 4.096 synthetischen Farbpaletten vertraut wirkte. Beim Farbstich steigt Rot um die angegebene Stufenzahl und Blau sinkt entsprechend oder umgekehrt.

| Änderung am Quadrat | Bisher | Mit Farbe und Position |
|---|---:|---:|
| Farbstich um 4 Stufen | 2.129 | 4.057 |
| Farbstich um 8 Stufen | 1.169 | 2.363 |
| Einen Streifen ersetzen | 414 | 363 |
| Alle vier Farben ersetzen | 7 | 0 |
| Reihenfolge umkehren | 4.096 | 31 |
| Streifen in acht Spalten um ein Pixel verschieben | 4.096 | 3.208 |
| Umriss in ein breites Rechteck ändern | 0 | 0 |

**Die Grenze.** Die Verschiebung verdeckte einen Teil des letzten Streifens und verbreiterte den ersten. Dadurch gingen 888 Treffer verloren. Eine vertraute Ansicht allein belegt die Identität eines gedrehten Objekts noch nicht.

Bei [120 lokalen und geteilten 3D-Vergleichen](tests/GradedFormChecks.cs) trennte ein Sprung um eine Farbstufe über eine Grenze bisher alle 120 Ansichten. Im neuen Modell blieben alle verbunden. Weitere Prüfungen umfassten 8.192 Farben und 6.656 räumliche Koeffizienten teilweise verdeckter Flächen. Alle Eingaben waren synthetisch. Flug, Aufmerksamkeit und Lautwahl bleiben unverändert.

[Alex’ Vergleiche von Farbe, Form und Material](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten die getrennten Kontrollen an. [Versuche mit Hühnern](https://pubmed.ncbi.nlm.nih.gov/25609782/) maßen Farbschwellen bei unterschiedlicher Beleuchtung. RGB-Bereiche und räumliche Gewichte sind technische Annahmen. Der Bildschirm liefert keinen Messwert für ultraviolettes Licht.

## Wenn sich die Pause ändert

Zwei Hörsignale liegen zehn Sekunden auseinander. Was verraten uns frühere Pausen von neun und elf Sekunden? Bei Pausen von 8 bis 32 Sekunden reichte die Datenlage im [bisherigen Vergleich](#welches-signal-vorher-stärker-war) bei **keiner von 5.120 Prognosen** für genau diesen Zeitabstand. Der [neue Beobachter](src/StressOrderTransfer.cs) konnte bei 4.779 davon andere Abstände einbeziehen. Wiederholung bedeutet, dass zweimal derselbe Signalweg überwog, entweder ein Klangmuster oder die Neuheit eines Wortes. Dabei können zwei verschiedene Wörter vorkommen.

Der Beobachter vergleicht Wiederholungen und Wechsel **für jeden früheren Zeitabstand getrennt**. Er rechnet zuerst beide Signalstärken, ihre Quadrate und ihr Produkt heraus. Dieselbe Stärke könnte bei zehn Sekunden eine Wiederholung und bei elf Sekunden einen Wechsel anzeigen. In allen drei Kontrollen, in denen Zeit, Stärke oder beides zusammen die Reihenfolge festlegten, unterblieb jede Übertragung. Die Schätzung für den genauen Abstand hat Vorrang. Auch ein gut belegter Abstand mit nur einer Reihenfolge sperrt die Übertragung.

Bei wenigen Daten bleiben die Beobachtungen zum gesuchten Abstand selbst außen vor. Die zwei Schätzungen gewichten benachbarte Abstände zunehmend schwächer, bis das Verhältnis in einer der beiden Richtungen den Faktor √2 oder 2 erreicht. Je mehr die Stärken von der Reihenfolge erklären, desto weniger zählt der Vergleich. Jede Seite braucht sechs effektive Beispiele und ein Gesamtgewicht von eins. Frühere Fehler bestimmen das Gewicht beider Schätzungen und der ursprünglichen Prognose. Beim zweiten Messwert steht die Prognose für die Stressänderung vom vierten zum fünften Wert fest. Der Beobachter lernt erst nach Bestätigung. Die [Anzeige](src/CareReading.cs) kennzeichnet Übertragungen. Sie beeinflussen weder Stress noch Handlungswahl.

**[Simulation](tests/StressOrderTransferStudy.cs).** In 32 Durchläufen folgten jeweils 160 weitere Lerngelegenheiten auf 320 anfängliche Episoden. Wenn nicht anders angegeben, lag die Wahrscheinlichkeit für einen Anstieg bei einer Wiederholung bei 0,8 und bei einem Wechsel bei 0,2. Der mittlere quadratische Fehler in Einheiten von 10⁻⁸ schließt unveränderte Prognosen ein.

| Spätere Episoden | Anzahl | Bisher | Mit Übertragung |
|---|---:|---:|---:|
| Wechselnde Abstände von 8 bis 32 Sekunden | 5.120 | 5,368 | 3,945 |
| Zusammenhang kehrt sich ab 20 Sekunden um | 5.120 | 5,393 | 4,525 |
| Zusammenhang verschwindet | 5.120 | 5,370 | 5,477 |
| Erster Fall je ungerader Sekundenzahl nach geraden Abständen | 384 | 5,314 | 3,694 |
| Gleiche Erstbegegnungen bei umgekehrtem Zusammenhang | 384 | 5,381 | 7,332 |

Bei 380 der 384 Erstbegegnungen gab es genug Anhaltspunkte für eine Übertragung. Kamen anfangs nur 8 und 32 Sekunden vor, fehlten frühere Übertragungsfehler. Die ersten Prognosen für 9 und 33 Sekunden blieben unverändert. Die [Nachrechnung von 483 Schätzungen aus Einzelbeobachtungen](tests/StressOrderTransferChecks.cs) ergab bei beiden Korrekturen Abweichungen unter 9 × 10⁻¹⁶.

[Alex’ Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) regten den Versuch mit neuen Beispielen an. [Zebrafinken in einer Rhythmusstudie](https://pubmed.ncbi.nlm.nih.gov/25725348/) übertrugen das Gelernte bei Tempowechseln nicht. [Bei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) wurden Corticosteronmetaboliten im Kot gemessen. Die Abstände, Gewichte und Stressskala hier sind Modellannahmen. Die Fehler zeigen, wie leicht ein vertrauter Zusammenhang den Beobachter in die Irre führen kann.

## Welches Signal vorher stärker war

Beim zweiten Körpermesswert überwiegt entweder ein Klangmuster oder die Neuheit eines Wortes. Hilft es, das vorherige stärkere Signal zu kennen? Nachdem sich der simulierte Zusammenhang umgekehrt hatte, sank der Fehler über 160 Prognosen in **28 von 32 Durchläufen**. Gegenüber der bisherigen Prognose stieg der mittlere quadratische Fehler bei den ersten 16 Prognosen um 3,458 × 10⁻⁸ und sank bei den letzten 16 um 1,270 × 10⁻⁸. Verschwand der Zusammenhang ganz, schadete die Erinnerung in allen 32 Durchläufen.

**[Was der Beobachter lernt](src/StressOrder.cs).** Zwei aufeinanderfolgende bestätigte Messreihen mit je fünf Werten müssen aus demselben Sinneskanal stammen. Beide Spitzen liegen im selben 0,05 breiten Bereich. Bei gleichem Abstand der zweiten Messungen und gleichem aktuell stärkeren Signal vergleichen wir Wiederholungen mit Wechseln. Auch zwei verschiedene Wörter können als Wiederholung zählen, wenn derselbe Signalweg überwiegt. Die [Anzeige](src/CareReading.cs) kann beide Signalwege, den Abstand in Sekunden, die erwartete Stressänderung von Messung 4 zu 5 und frühere Fehler an denselben Fällen zeigen. Hier werden weder Aufnahmen noch einzelne Wörter gespeichert. Die Schätzung beeinflusst weder Stress noch Entscheidungen.

Jedes Paar zählt mit dem Produkt beider Gewichte. Der Beobachter lernt aus den Fehlern der [bisherigen Prognose](src/StressStrength.cs). Er rechnet beide Signalstärken, ihre Quadrate und ihr Produkt aus Fehler und Wiederholungsmerkmal heraus. Für Wechsel und Wiederholungen braucht er je sechs effektive Beispiele mit mindestens einer Gewichtseinheit. Beim langen Gedächtnis bleiben nach zehn geeigneten Paaren 97 % des Gewichts erhalten, beim kurzen bereits nach einem Paar. Frühere Fehler bestimmen die Mischung mit der bisherigen Prognose. Erst bestätigte Ergebnisse zählen. Die [Nachrechnung aus Einzelwerten](tests/StressOrderChecks.cs) ergab bei 794 Korrekturpaaren Abweichungen unter 7 × 10⁻¹⁷.

**[Wechsel der Folge](tests/StressOrderStudy.cs).** Nach 320 Episoden auf vier Stufen von 0,821 bis 0,824 lernten die Modelle bei 0,8225 weiter. Die Abstände betrugen 8 oder 32 Sekunden. Je nach Merkmal folgte mit 80 % oder 20 % Wahrscheinlichkeit ein Anstieg, ohne Zusammenhang mit 50 %. Jede Zeile zeigt die mittleren quadratischen Fehler für 5.120 spätere Prognosen in Einheiten von 10⁻⁸. Reichten die jüngsten Beispiele nicht aus, griff die kurze Schätzung auf die lange zurück.

| Merkmal für einen späteren Anstieg | Bisher | Lang | Kurz | Mischung |
|---|---:|---:|---:|---:|
| Wiederholung | 5,368 | 3,428 | 3,586 | 3,474 |
| Wechsel | 5,370 | 3,558 | 3,692 | 3,600 |
| Wiederholung bei 8 s, Wechsel bei 32 s | 5,392 | 3,547 | 3,700 | 3,592 |
| Erst Wiederholung, danach Wechsel | 5,393 | 7,639 | 5,100 | 5,150 |
| Erst Wiederholung, danach kein Zusammenhang | 5,370 | 6,351 | 5,734 | 5,720 |
| Durchgehend unabhängig | 5,354 | 5,413 | 5,466 | 5,408 |

**Grenzen.** Nach dem Wechsel auf 9 und 33 Sekunden hatten 2.957 von 5.120 Vergleichen genügend Belege. Bei gleichverteilten ganzzahligen Abständen von 8 bis 32 Sekunden blieb keiner übrig. Auch in fünf Kontrollen, in denen der Abstand, eine der Spitzen oder beide zusammen die Reihenfolge verrieten, unterblieb der Vergleich. Komplexere Abhängigkeiten können bestehen bleiben.

[Alex übertrug eine Beziehung auf neue Beispiele](https://pubmed.ncbi.nlm.nih.gov/1935007/). Das regte uns zur neuen Stufe an. Bei [Zebrafinken](https://pmc.ncbi.nlm.nih.gov/articles/PMC7217825/) hing die neuronale Antwort auf einen wiederholten Laut von der vorherigen Folge ab. Bei [Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) wurden Hormonabbauprodukte im Kot gemessen. Abstände, Stressskala und Gedächtnisraten sind Modellannahmen. Der Vergleich erlaubt keine Aussage darüber, was ein Vogel empfindet.

## Wenn der alte Hinweis in die falsche Richtung weist

Ein bekanntes Wort kündigte bisher eine Wiederholung des letzten visuellen Ergebnisses an. Nach einer längeren Pause folgt stattdessen eher ein Wechsel. In [48 simulierten Durchläufen](tests/SightTransferStudy.cs) lernte der Beobachter aus seinen Fehlern, ohne den Zeitpunkt des Wechsels zu erfahren. Bei 96 Sekunden sank der mittlere quadratische Fehler der ersten 16 Paare von **0,2933 auf 0,2755**. Ohne Übertragung lag er bei 0,2851. Blieb die Beziehung bestehen, kostete die Korrektur anfangs etwas Genauigkeit (0,1996 auf 0,2004).

**[Was sich durch Erfahrung ändert](src/SightResidual.cs).** Vor dem Ergebnis hält der Beobachter fest, ob Hinweise aus anderen Pausen eher für oder gegen eine Erkennung sprechen. Er vergleicht frühere Prognosefehler beider Richtungen bei ähnlichen Pausen. Nach Treffern und Fehltreffern rechnet er den Trend mit der logarithmierten Pause getrennt heraus. Dann schätzt er eine gemeinsame Steigung. Stärkere Kontraste zählen mehr. Das Gewicht halbiert sich nach 32 bestätigten Übergängen. Die Korrektur bleibt auf die Stärke des aktuellen Kontrasts begrenzt. Reicht die Dauer von 96 oder 100 Sekunden aus, um die Richtung zu erkennen, bleiben [alle 160 Prognosen](tests/SightResidualChecks.cs) unverändert.

**[Zwei neue Pausenbereiche](tests/SightResidualStudy.cs).** In 160 anfänglichen Paaren kündigte X mit 80 % und Y mit 20 % Wahrscheinlichkeit eine Wiederholung an, außer in der Zufallskontrolle. Das bekannte Wort wechselte die Position und bekam jedes Mal einen neuen Begleiter. Pausen von 88–104 und 176–208 Sekunden wechselten in zufälliger Reihenfolge. Jede Zeile umfasst alle 5.120 späteren Prognosen aus 32 Durchläufen. Eine Kontrolle nutzt alle früheren Fehler ohne Gewichtung nach Ähnlichkeit der Pausen, eine andere schätzt getrennte Steigungen nach Treffern und Fehltreffern. Kleinere Werte sind besser.

| Spätere Beziehung | Bisher | Bereiche zusammen | Getrennte Steigungen | Lokale Korrektur |
|---|---:|---:|---:|---:|
| Unverändert | 0,1795 | 0,1720 | 0,1778 | 0,1765 |
| Umgekehrt | 0,2118 | 0,2094 | 0,2100 | 0,2094 |
| Umkehr nur nach längeren Pausen | 0,2144 | 0,2037 | 0,2058 | 0,2016 |
| Umkehr nur nach Treffern | 0,1766 | 0,1785 | 0,1763 | 0,1770 |
| Verschwindet | 0,2572 | 0,2593 | 0,2580 | 0,2578 |
| Durchgehend zufällig | 0,2552 | 0,2555 | 0,2553 | 0,2553 |
| Nur der Pausenbereich zählt | 0,1963 | 0,1980 | 0,1968 | 0,1969 |

Bei unveränderter Beziehung schnitt die gemeinsame Schätzung über alle Pausen am besten ab. Bei einer Umkehr nur nach längeren Pausen verbesserte die lokale Korrektur die bisherige Prognose in allen 32 Durchläufen. Verschwand die Beziehung, stieg der Fehler. Die [Anzeige](src/CareReading.cs) vergleicht nur passende Klassen und gewichtet jedes Sprachfenster gleich. Die Sitzungsdaten dienen allein der Beobachtung.

[Alex’ Übertragung auf unbekannte Objektmerkmale](https://pubmed.ncbi.nlm.nih.gov/16812572/) und [Umkehrversuche mit veränderten Zeitabständen bei Tauben](https://pubmed.ncbi.nlm.nih.gov/23066981/) regten unterschiedliche Kontrollen an. Die synthetischen Prognosen betreffen die nächste Erkennung. Wortverständnis lässt sich daraus nicht ableiten.

## Wenn die Stärke die Quelle verrät

Bei vier aufeinanderfolgenden Signalstärken von **0,821 bis 0,824** war abwechselnd das Klangmuster oder die Neuheit eines Wortes stärker. Die [vorige Schätzung](#wenn-zwei-signale-fast-gleich-stark-sind) ließ alle 3.840 Vergleiche zu, obwohl die Stärke allein die Quelle verriet. Die [neue Schätzung](src/StressStrength.cs) ließ keinen davon zu. Variierte die Quelle unabhängig und sagte die spätere Stressänderung voraus, blieben alle 3.840 Vergleiche erhalten. Wir verwendeten [simulierte Folgen](tests/StressStrengthStudy.cs).

**Wie Erfahrung zählt.** Der [Beobachter](src/StressNeighbours.cs) sucht je Sinneskanal frühere bestätigte Signale mit einem Abstand unter 0,01. Er beginnt beim kleinsten Abstand und behandelt gleiche Abstände gemeinsam. Bei den ersten sechs effektiven Beobachtungen muss jede Quelle mindestens ein halbes typisches Gewicht beitragen. Das typische Gewicht ist die Summe der Gewichtsquadrate geteilt durch das Gesamtgewicht. Der Beobachter sucht insgesamt 24 effektive Beobachtungen und verlangt je Quelle sechs mit zusammen mindestens einer Gewichtseinheit. Die effektive Anzahl ist das Quadrat des Gesamtgewichts geteilt durch die Summe der Gewichtsquadrate. Fehlt die Grundlage für den Vergleich, können frühere Fehler bei ähnlicher Stärke die Körperprognose weiterhin verfeinern. Dabei werden beide Quellen zusammengefasst. Die breitere Schätzung kann die Quelle weiterhin berücksichtigen. Die [Anzeige](src/CareReading.cs) nennt fehlende lokale Belege. Dieser Sitzungsspeicher enthält weder Tonaufnahmen noch Wortidentitäten und wählt keine Handlung aus.

**Wie viel Erfahrung hilft?** In [16 Durchläufen](tests/StressNeighbourChecks.cs) schwankten 64 Stufen um bis zu 4 % ihres Abstands. Jede Zeile zählt die feineren Vergleiche in den nächsten 120 Episoden pro Durchlauf. Nach jedem bestätigten Ergebnis lernte der Beobachter weiter.

| Zuordnung und Reihenfolge | Frühere Episoden je Durchlauf | Nur größeres Umfeld | Beide Bereiche |
|---|---:|---:|---:|
| Durch Stärke bestimmt, zyklisch | 240 | 1.920 | 1.920 |
| Durch Stärke bestimmt, zyklisch | 960 | 1.920 | 0 |
| Durch Stärke bestimmt, zufällig | 240 | 1.884 | 1.531 |
| Durch Stärke bestimmt, zufällig | 960 | 1.853 | 50 |
| Unabhängig, zufällig | 960 | 1.917 | 1.882 |

Die übrigen 50 Vergleiche zeigen die Grenze bei dünner Datenlage. Bei vier Stufen sank der mittlere quadratische Fehler für die Stressänderung von Messung 4 zu 5 in Einheiten von 10⁻⁸ von 3,118 auf 3,104. Bei einem abklingenden Signal stieg er von 3,486 auf 3,501. Eine unabhängige Rechnung bestätigte 492 Auswertungen mit Abweichungen unter 6 × 10⁻¹⁴.

[Alex’ Transfertests](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten Versuche mit unbekannten Werten an. Bei [Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) wurden Hormonabbauprodukte in Ausscheidungen gemessen. [Messungen an Zebrafinken](https://pubmed.ncbi.nlm.nih.gov/18287545/) unterschieden Überraschung und Schallintensität. Schwellen und Stresswert sind Modellannahmen. [Forschung zur Vergleichbarkeit](https://pubmed.ncbi.nlm.nih.gov/4005368/) zeigt, wie zusätzliche Vergleiche an Aussagekraft verlieren können.

## Wenn zwei Signale fast gleich stark sind

In 3.840 simulierten Episoden überwog das Wortsignal nur bei der mittleren von drei Stufen, 0,821, 0,822 und 0,823. Der bisherige Beobachter ließ jedes Mal einen Quellenvergleich zu. Die [feinere Schätzung](src/StressStrength.cs) ließ **keinen** zu. Die Stärke allein verriet schon die Quelle. Die spätere Änderung des simulierten Stresses ließ sich weiterhin schätzen.

**Lernen aus einer Begegnung.** Oberhalb von 0,65 aktiviert das interne Signal bis zu zwei benachbarte Messstellen im Abstand von 0,005. Sie teilen das Gewicht einer Beobachtung nach Abstand auf. Die [Schätzung](src/StressSignal.cs) berücksichtigt den Ausgangsstress, den hörbedingten Anstieg, den Rest der ersten Änderung und einen quadratischen Verlauf über die Stärke. Ein Quellenvergleich erfordert je sechs effektive Beobachtungen beider Eingänge an derselben Stelle. Geeignete Stellen müssen mindestens die Hälfte des Anfragegewichts abdecken. Auch der breitere Vergleich muss möglich sein. Von der feinen Erinnerung bleiben nach zehn geeigneten Episoden 97 % erhalten, von den Prognosefehlern nach jeder Episode 97 %. Jedes bestätigte Ergebnis zählt nur einmal. Die [Anzeige](src/CareReading.cs) meldet fehlende Vergleichsdaten. Die Prognosen steuern keine Reaktion.

**[Wechsel der Bedingungen](tests/StressStrengthStudy.cs).** In 32 Durchläufen mit jeweils 240 ersten und 120 weiteren Episoden wechselte der Ausgangsstress von 0,31 oder 0,54 auf 0,34 oder 0,57. Die mittlere Stufe (0,810, 0,822 und 0,834) oder ein stärkeres Wortsignal sagte einen erneuten Anstieg mit 80 % statt 20 % Wahrscheinlichkeit voraus. Bei gemeinsamer Wirkung galt der Mittelwert. In den beiden Zeilen „Danach“ variierten Quelle und Stärke nach anfänglicher Kopplung unabhängig. Bei der Verschiebung stiegen alle Stufen um 0,007. Die Tabelle zeigt mittlere quadratische Fehler für die Änderung von Messung 4 zu 5 in Einheiten von 10⁻⁸. Beide feinen Varianten nutzen bei fehlenden Vergleichsdaten die bisherige Prognose. Die kurze Erinnerung behält 97 % pro Episode. Die letzte Spalte zählt mögliche Quellenvergleiche mit längerer Erinnerung.

| Prädiktor für den späteren Anstieg | Bisher | Fein, kurze Erinnerung | Fein, längere Erinnerung | Quellenvergleiche |
|---|---:|---:|---:|---:|
| Gekoppelt | 3,302 | 3,275 | 3,126 | 0 |
| Gekoppelt, Stufen verschoben | 3,300 | 3,323 | 3,232 | 0 |
| Danach Stärke | 4,513 | 3,300 | 3,134 | 2542 |
| Danach Quelle | 3,367 | 3,464 | 3,481 | 2542 |
| Immer Stärke | 4,421 | 3,271 | 3,107 | 3840 |
| Immer Quelle | 3,361 | 3,373 | 3,261 | 3840 |
| Beide | 4,390 | 4,172 | 3,968 | 3840 |
| Zufall | 4,615 | 4,641 | 4,537 | 3840 |
| Drei enge Stufen | 3,302 | 3,275 | 3,126 | 0 |
| Vier abwechselnde Stufen | 3,211 | 3,242 | 3,118 | 3840 |
| Abklingendes Signal | 3,739 | 3,739 | 3,486 | 6 |

**Eine Grenze.** Bei vier abwechselnden Stufen von 0,821 bis 0,824 verriet die Stärke erneut die Quelle. Die quadratische Korrektur übersah das Muster in allen 3.840 Fällen. Als nach der Trennung allein die Quelle informativ blieb, war die längere Erinnerung nur in einem von 32 Durchläufen genauer als die bisherige Schätzung.

**Abklingendes Signal.** Wir erfassten ein Signal der Anfangsstärke eins nach zufälligen Zeiten bis 0,45 s mit der [vorhandenen Abklingfunktion](src/Cognition.cs). Ein Wert zwischen 0,78 und 0,88 sagte den späteren Anstieg voraus. Für 3.561 von 3.840 Fällen lag eine bisherige Vergleichsprognose vor. Davon erlaubten mit längerer Erinnerung 2.089 eine kombinierte Prognose, mit kurzer keine. Nur sechs erlaubten den feinen Quellenvergleich. [Unabhängige Rechnungen](tests/StressStrengthChecks.cs) bestätigten 417 Prognosen in zwei Kanälen.

[Alex verglich Objekte mit ungewohnten Merkmalen](https://pubmed.ncbi.nlm.nih.gov/16812572/). Das regte den Wechsel der Bedingungen an. [Eine Graupapageienstudie](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) maß Corticosteronmetaboliten im Kot. [Messungen an Zebrafinken](https://pubmed.ncbi.nlm.nih.gov/18287545/) verglichen Überraschung und Schallintensität. Internes Signal, Abstände und Gedächtniszeiten sind Modellannahmen. Sie messen kein subjektives Erleben.

## Nach einer längeren Pause

Ein vertrautes Wort steht in einem neuen Paar plötzlich am Ende. Zum ersten Mal dauert die Pause 96 Sekunden. Wiederholt der Bilddetektor sein letztes Ergebnis? Als sich der Zusammenhang umkehrte, lag der Fehler der neuen Mischung bei den ersten 16 Paaren in allen 48 Simulationen unter dem bisherigen Wert. **Ohne die übertragene Prognose war der mittlere Fehler noch kleiner.** Blieb der Zusammenhang bestehen, schnitt die bisherige Schätzung am besten ab.

**Woher die Daten stammen.** In jedem entfernten [Zeitbereich](src/SightNeighbours.cs) vergleichen wir das Wort mit anderen Wörtern, getrennt nach vorheriger Erkennung und Nichterkennung. Beide Vergleiche müssen im selben Bereich auch nach Korrektur für die logarithmierte Pausenlänge möglich sein. Jede Beobachtung teilt ihr Gewicht auf benachbarte Bereiche auf. Bis zu zwei Rasterschritte um die aktuelle Pause bleiben ausgeschlossen. So fließt keine lokale Beobachtung in den entfernten Vergleich ein. Der [Beobachter](src/SightTransfer.cs) bündelt nur die Differenz der beiden Worteffekte mit einem Strafgewicht von eins. Frühere Fehler bestimmen die Stärke der Korrektur.

**[Wechsel der Pause](tests/SightTransferStudy.cs).** Jedes Begleitwort war neu. In den ersten 160 Paaren wiederholte sich das Ergebnis bei X mit 80 % und bei Y mit 20 % Wahrscheinlichkeit. Beim Positionswechsel blieb die Beziehung bestehen, kehrte sich um oder entfiel. In den Zeitkontrollen übernahm die mittlere Pause (22–26 s) die Rolle von X und beide Extreme (11–13 und 44–52 s) die Rolle von Y. Wort und Pause stimmten zufällig, mit 90 % Wahrscheinlichkeit oder immer überein. Bei 96 s lag die Wiederholungswahrscheinlichkeit in diesen Kontrollen bei 50 %, im Zufallsfall durchgehend bei 50 %.

| Muster | Bisher | Übertragung | Ohne Übertragung | Neue Mischung | Geeignet / 7.680 |
|---|---:|---:|---:|---:|---:|
| Stabil | 0,1915 | 0,1919 | 0,2039 | 0,1996 | 406 |
| Umgekehrt | 0,3142 | 0,3440 | 0,2851 | 0,2933 | 418 |
| Entfällt | 0,2808 | 0,2848 | 0,2718 | 0,2740 | 394 |
| Nur Pause | 0,2867 | 0,2873 | 0,2868 | 0,2869 | 395 |
| Pause, 90 % gekoppelt | 0,2745 | 0,2754 | 0,2745 | 0,2746 | 429 |
| Pause, vollständig gekoppelt | 0,2751 | 0,2813 | 0,2751 | 0,2751 | 0 |
| Zufall | 0,2638 | 0,2642 | 0,2639 | 0,2639 | 406 |

Die mittleren quadratischen Fehler betreffen die ersten 16 neuen Paare pro Durchlauf. Die letzte Spalte zählt geeignete Fälle unter **allen 160** pro Durchlauf. Nur wenn ein entfernter Vergleich möglich ist und ein lokaler fehlt, mischt das Modell die bisherige Prognose, eine lokale Zeitschätzung und deren korrigierte Fassung. Frühere Fehler bei ähnlichen Pausen bestimmen die Gewichte. Die Kontrolle lässt die dritte Option weg. Ohne entfernte Vergleichsdaten entspricht die Spalte Übertragung der Zeitschätzung. Außerhalb geeigneter Fälle bleibt die bisherige Prognose erhalten. [Unabhängige Rechnungen](tests/SightTransferChecks.cs) bestätigten 599 Vergleiche in drei Kameraserien. Die Werte bleiben in der Sitzung und dienen nur der [Anzeige](src/CareReading.cs).

[Alex verglich Objekte mit ungewohnten Merkmalen](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Taubenversuche](https://pubmed.ncbi.nlm.nih.gov/7175446/) variierten den Abstand zwischen Durchgängen und die Verzögerung innerhalb eines Durchgangs getrennt. Pausen und Prognosen sind Modellannahmen. Eine Detektorprognose belegt kein Wortverständnis.

## Wenn das mittlere Signal immer von einem Wort stammt

Die Neuheit eines Wortes liefert jede mittlere Aktivierung, das Klangmuster jede niedrige und hohe. Die [gemeinsame Schätzung](#zwei-gründe-für-denselben-anstieg) erlaubte in allen 3.840 Testfolgen einen Quellenvergleich. Der [neue Vergleich](src/StressSignal.cs) fand bei ähnlicher Stärke **keine einzige** Folge mit genügend Belegen für eine Trennung. Die spätere Änderung des simulierten Stresses ließ sich dennoch schätzen.

**Was im Gedächtnis ankommt.** Beim zweiten Körpermesswert erfasst der Beobachter die stärkere interne Aktivierung, bevor der Körper ihre Wirkung nach dem verbleibenden Stressbereich skaliert. Dieser Wert unterscheidet sich vom Mikrofonpegel. Je Sinneskanal erhält jeder der sieben Bereiche mit Breite 0,05 oberhalb von 0,65 einen eigenen Grundwert. Nur Abweichungen innerhalb der Bereiche tragen zu den gemeinsamen Steigungen bei. Im aktuellen Bereich braucht jede Quelle mindestens sechs effektive Beobachtungen. Gleichstand und fehlender Anstieg zählen nicht. Die [Anzeige](src/CareReading.cs) weist auf fehlende lokale Belege hin. Die kombinierte Prognose darf die gemeinsame Schätzung weiter nutzen. Frühere Fehler an denselben Folgen bestimmen die Gewichtung.

**[Veränderte Bedingungen](tests/StressPeakStudy.cs).** In 32 Läufen wechselte der Anfangsstress nach 240 Folgen von 0,31 oder 0,54 auf 0,34 oder 0,57. Die Aktivierungen 0,72, 0,82 und 0,92 stiegen um 0,007. In 120 weiteren Folgen lief das Lernen weiter. Mittlere Aktivierung oder ein stärkeres Wortsignal sagte einen späteren Anstieg mit 80 % statt 20 % Wahrscheinlichkeit voraus. Bei beiden zusammen galt der Mittelwert der Wahrscheinlichkeiten. In den Zeilen mit „danach“ waren Stärke und Quelle erst gekoppelt, dann unabhängig. Die mittleren quadratischen Fehler für die Änderung von Messwert 4 zu 5 stehen in Einheiten von 10⁻⁸. Erfolge zählen Läufe, in denen die Mischung die gemeinsame Schätzung übertraf.

| Prädiktor | Gemeinsam | Nach Bereich | Mischung | Erfolge / 32 |
|---|---:|---:|---:|---:|
| Gekoppelt | 3,125 | 3,053 | 3,102 | 22 |
| Danach Stärke | 4,445 | 3,061 | 3,132 | 32 |
| Danach Quelle | 3,152 | 4,143 | 3,231 | 1 |
| Stets Stärke | 4,339 | 3,059 | 3,099 | 32 |
| Stets Quelle | 3,155 | 3,244 | 3,174 | 6 |
| Beide | 4,218 | 3,994 | 4,015 | 29 |
| Unabhängig | 4,524 | 4,617 | 4,552 | 4 |
| Gekoppelt in einem Bereich | 3,129 | 3,129 | 3,129 | 0 |

**Grenzen.** Wenn nach der Trennung allein die Quelle zählte, verlor die Mischung 30 Läufe und erzielte einen Gleichstand. Lagen alle drei Ausgangswerte (0,810, 0,822, 0,834) in einem Bereich, übersahen beide Modelle die Mehrdeutigkeit. [Unabhängige Gleichungen](tests/StressPeakChecks.cs) bestätigten 442 Vergleiche. Die Statistik gilt für eine Sitzung und steuert keine Reaktion.

[Alex’ Vergleiche mit unbekannten Merkmalen](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten den Wechsel an. Eine [Studie an Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) untersuchte Hormonmetaboliten im Kot. Bei [Zebrafinken](https://pubmed.ncbi.nlm.nih.gov/26407661/) wurden Reaktionen auf Rufe unterschiedlicher Männchen verglichen. Bereiche und Stressgleichung sind Modellannahmen. Daraus lässt sich das Empfinden eines Vogels nicht ableiten.

## Zwei Gründe für denselben Anstieg

Zwei Geräusche können den simulierten Stress gleich stark erhöhen. Hilft es zu wissen, ob das Klangmuster oder die Neuheit eines Wortes das stärkere Signal lieferte? Für jeden gewählten Sinneskanal hält der [Beobachter](src/StressSignal.cs) beim zweiten Messwert zwei Prognosen für die Änderung von Messwert 4 zu 5 fest. Beide berücksichtigen den Anfangswert, den akustischen Anstieg und die restliche Änderung von 1 zu 2. Nur die zweite unterscheidet die Quellen. Die [Körpergleichung](src/Life.cs) bleibt gleich.

**Erfahrung.** Jede bestätigte Folge von fünf Messungen erhält 97 % des bisherigen Gewichts im jeweiligen Kanal. Gleichstand und fehlender Anstieg zählen nicht. Für beide Quellen sind jeweils mindestens sechs effektive Beobachtungen nötig. Erklären die Kontrollgrößen die Quelle vollständig durch eine lineare Beziehung, entfällt der Vergleich. Nichtlineare Zusammenhänge können ihn weiterhin verfälschen. Die Mischung lernt aus früheren Fehlern mit einem Abschlag für unsichere Schätzungen. Der Beobachter speichert nur Statistiken für die Sitzung und steuert keine Handlung.

**[Künstliche Folgen](tests/StressSignalStudy.cs).** In 32 Läufen wechselten die Anfangswerte nach 240 Folgen von 0,36 und 0,54 auf 0,38 und 0,56. Die Wahrscheinlichkeit eines letzten Anstiegs lag beim stärkeren Wortsignal bei 0,8 und beim stärkeren Klangmuster bei 0,2. Bei Unabhängigkeit betrug sie durchgehend 0,5. Für 120 weitere Folgen blieb der Zusammenhang bestehen, kehrte sich um oder entfiel. Das Lernen lief weiter. Die Kontrolle vertauscht nur die Quellen bei gleicher Phase, gleichem Anfangswert und gleicher früher Signalspitze. Alle fünf Messwerte bleiben erhalten. Die Tabelle zeigt mittlere quadratische Fehler in Einheiten von 10⁻⁸ für je 3.840 Prognosen. Erfolge zählen Läufe, in denen die Mischung besser abschnitt als das Körpermodell.

| Zusammenhang | Körper | Mit Quelle | Mischung | Vertauscht | Erfolge / 32 |
|---|---:|---:|---:|---:|---:|
| Stabil | 4,250 | 2,850 | 2,935 | 4,261 | 32 |
| Umgekehrt | 4,247 | 3,703 | 3,726 | 4,257 | 32 |
| Entfallen | 4,249 | 4,455 | 4,346 | 4,254 | 4 |
| Unabhängig | 4,246 | 4,295 | 4,262 | 4,247 | 0 |

Nach der Umkehr kostete die Mischung bei den ersten 12 Prognosen 1,671 zusätzliche Einheiten und sparte bei den letzten 60 je 1,213. Entfiel der Zusammenhang, kostete sie zuletzt noch 0,018. Eine [unabhängige Rechnung](tests/StressSignalChecks.cs) prüfte 277 Prognosen über zwei Kanäle. Alle Zahlen betreffen die Software.

**Einordnung.** Eine [Studie an Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) untersuchte ausgeschiedene Corticosteronmetaboliten im Zusammenhang mit Gefiederschäden. Bei [Zebrafinken](https://pubmed.ncbi.nlm.nih.gov/26407661/) wurden Reaktionen auf Rufe des Partners und fremder Männchen verglichen. [Alex’ Vergleiche mit unbekannten Merkmalen](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten den Wechsel der Bedingungen an. Zeitskala, Quellen und Gewichte sind Modellannahmen. Die Anzeige bestimmt weder Sprecher noch Hormonwerte oder Ursachen.

## Wenn die mittlere Pause zählt

Auf 22–26 Sekunden Pause folgt X, auf 11–13 oder 44–52 Sekunden folgt Y. Damit ist das Wort durch die Pause bestimmt. Der [bisherige lineare Vergleich](#das-wort-oder-die-pause) ergab dennoch für alle 5.120 Testpaare einen schätzbaren Wortkontrast. Eine Gerade erfasst den Gipfel in der Mitte nicht. Der [neue lokale Vergleich](src/SightNeighbours.cs) fand bei denselben Paaren **keine einzige Gelegenheit**, Wort und Zeit getrennt auszuwerten.

**Was gelernt wird.** Für jeden visuellen Detektor vergleicht der Beobachter ähnlich lange Sprachintervalle. Er führt getrennte Summen nach Erkennung und Ausbleiben einer Erkennung. Die erste abgeschlossene Beobachtungsfolge verankert ein Gitter mit dem Faktor 1,25 zwischen benachbarten Zeiten. Jedes logarithmierte Intervall verteilt sich linear auf zwei Nachbarpunkte. Wir normieren die beiden Gewichte auf Einheitslänge. Das Skalarprodukt beträgt bei gleichen Intervallen eins und ab einem Verhältnis von 1,5625 null. Nach 32 bestätigten Übergängen halbiert sich der Einfluss. Innerhalb der lokalen Gruppen rechnen wir den linearen Zeittrend heraus. Für beide vorherigen Ergebnisse muss ein Wortvergleich möglich bleiben. Feinere Muster können entgehen.

**[Simulierte Folgen](tests/SightNeighbourStudy.cs).** In 32 Durchläufen mit je 320 Paaren bekam das vertraute Wort jedes Mal einen neuen Partner und wechselte nach der Hälfte die Position. Bei mittlerer Pause oder X wiederholte sich das letzte Detektorergebnis mit 80 % Wahrscheinlichkeit, im Gegenfall mit 20 %. Wenn beides zählte, mittelten wir die Wahrscheinlichkeiten. Die Tabelle zeigt mittlere quadratische Fehler der letzten 160 Prognosen pro Durchlauf. Die neue Mischung gewichtet die alte und die lokale Prognose anhand früherer Fehler. Die letzte Spalte zählt Durchläufe mit geringerem Fehler als zuvor.

| Hinweis auf Wiederholung | Alte Mischung | Ähnliche Pausen | Ähnliche Pausen mit Wort | Neue Mischung | Besser |
|---|---:|---:|---:|---:|---:|
| Wort und Pause untrennbar | 0,18067 | 0,18392 | 0,18392 | 0,18134 | 10/32 |
| Nach Trennung nur Pause | 0,25962 | 0,17889 | 0,17885 | 0,18198 | 32/32 |
| Nach Trennung nur Wort | 0,17583 | 0,24364 | 0,21717 | 0,17859 | 0/32 |
| Durchgehend Pause | 0,25634 | 0,17784 | 0,17781 | 0,17798 | 32/32 |
| Durchgehend Wort | 0,17682 | 0,24075 | 0,20201 | 0,17882 | 0/32 |
| Durchgehend beides | 0,24309 | 0,24124 | 0,23542 | 0,23565 | 24/32 |
| Unabhängige Ergebnisse | 0,25623 | 0,25635 | 0,25640 | 0,25628 | 8/32 |

**Grenzen.** Wenn allein das Wort zählte, blieben durch die Aufteilung nach Pause weniger Beispiele pro Vergleich. Die alte Prognose gewann jeden Durchlauf. Die [Anzeige](src/CareReading.cs) behält beide Ergebnisse. [Unabhängige Matrixrechnungen](tests/SightNeighbourChecks.cs) bestätigten 327 lokale Kontraste. Hinzu kommen nur Sitzungsstatistiken. Der Beobachter wählt weder Laute noch Handlungen.

[Alex’ Vergleiche mit ungewohnten Paaren](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten den Partnerwechsel an. [Versuche mit Tauben](https://pubmed.ncbi.nlm.nih.gov/7175446/) variierten den Abstand zwischen Versuchen und die Verzögerung innerhalb eines Versuchs. Pausen und Gewichte sind Modellannahmen. Die Vorhersage eines Detektorergebnisses belegt kein Sprachverständnis.

## Wenn das bisherige Muster verschwindet

Sollten vier überraschende Begegnungen mehr zählen als eine lange Vorgeschichte? Bei unserer [Stressprognose](#der-gleiche-anstieg-mit-zwei-enden) half ein zweites, kürzeres Gedächtnis, wenn ein Zusammenhang dauerhaft die Richtung wechselte. Bei einer Umkehr über nur vier Begegnungen hatte die bisherige Schätzung den kleineren mittleren Fehler. Beide Verläufe bleiben verfügbar.

**[Wie die Gewichtung entsteht](src/StressRetention.cs).** Beim zweiten Messwert entstehen drei Prognosen für die Änderung von Messwert 4 zu 5. Sie nutzen den Ausgangswert, die bisherige Mischung mit 97 % Gewichtserhalt und eine Schätzung aus jüngeren Daten des aktuellen Kanals. Letztere behält nach jeder bestätigten Folge von fünf Messungen im selben Kanal 80 % des bisherigen Gewichts. Nach vollständigen Begegnungen in anderen Kanälen bleiben 97 %. Wiederholte Bilder liefern keine zusätzlichen Belege.

Für jedes Paar quadratischer Fehler *a*, *b* erhält die erste Prognose (*b* − *a*) / (*a* + *b*) Punkte. Bei einer Summe von höchstens 10⁻²⁸ zählt der Vergleich null. Wir multiplizieren jedes Gewicht mit dem Exponentialwert seiner mit der Reizstärke gewichteten Punktesumme. Nach der Normierung verschieben wir die Gewichte um 3 % in Richtung Gleichverteilung. Ohne gemeinsamen Vergleich erfolgt nur dieser letzte Schritt. Die [Anzeige](src/CareReading.cs) vergleicht frühere Fehler an denselben Beispielen. Bei zu wenig jüngeren Daten bleibt die bisherige Prognose. [Unabhängige Rechnungen](tests/StressRetentionChecks.cs) rekonstruieren Schätzung und Gewichte aus der Vorgeschichte. Stress und Handlungswahl bleiben unbeeinflusst.

**[Künstliche Folgen](tests/StressRetentionStudy.cs).** Die beiden Kanäle beginnen mit entgegengesetzten Steigungen, außer bei durchgehend unabhängigen Änderungen. Nach 256 Begegnungen wechseln wir die Ausgangswerte und variieren den Zusammenhang ohne Hinweis an das Modell. Jede Zeile zeigt den mittleren quadratischen Fehler in Einheiten von 10⁻⁸ für 32 neue Durchläufe zu je 128 Prognosen. Die letzte Spalte zählt Durchläufe, in denen die adaptive Gewichtung besser als die lange Vorgeschichte abschnitt.

| Zusammenhang | Ausgangswert | Lang | Kurz | Gleich gewichtet | Adaptiv | Besser |
|---|---:|---:|---:|---:|---:|---:|
| Stabil | 1,09533 | 0,01540 | 0,01919 | 0,13770 | 0,01800 | 0 |
| Verschwindet | 0,02700 | 0,11247 | 0,09743 | 0,05456 | 0,05937 | 32 |
| Kehrt sich um | 1,09849 | 0,60737 | 0,33194 | 0,48417 | 0,29715 | 32 |
| Umkehr für vier Begegnungen | 1,09200 | 0,16849 | 0,21472 | 0,27520 | 0,17480 | 9 |
| Fällt für 48 Begegnungen weg | 0,68428 | 0,22177 | 0,15394 | 0,22768 | 0,12908 | 32 |
| Durchgehend unabhängig | 0,01453 | 0,01481 | 0,01919 | 0,01500 | 0,01593 | 0 |
| Entfällt in einem Kanal | 0,57048 | 0,05928 | 0,05820 | 0,09680 | 0,04009 | 31 |
| Allmähliche Umkehr | 0,38895 | 0,16654 | 0,04742 | 0,11422 | 0,04710 | 32 |

Als der Zusammenhang verschwand, war der Fehler der adaptiven Schätzung immer noch mehr als doppelt so hoch wie beim Ausgangsmodell. In einer weiteren Umkehr mit ungleichen Häufigkeiten, wechselnder Reizstärke und mehr Rauschen reichten die jüngeren Daten im seltenen Kanal für **362 von 1.010** Begegnungen und im häufigen für **3.059 von 3.086**. Einschließlich der 675 Fälle mit bisheriger Prognose sank der mittlere Fehler von 0,29037 auf 0,21799.

**Grenzen.** [Alex’ Übertragung von Größenverhältnissen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte den Wechsel der Ausgangswerte an. [Zwei andere Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29656091/) lernten Umkehrungen bei der Unterscheidung von Farben. [Experimente zu menschlichen Zielbewegungen](https://journals.plos.org/plosbiology/article?id=10.1371%2Fjournal.pbio.0040179) untersuchten unterschiedliche Lernraten. Die Zeitskalen und Gewichte sind Modellannahmen. Die Studien liefern keine Kalibrierung für Stress bei Graupapageien.

## Der gleiche Anstieg mit zwei Enden

Zwei simulierte Stressverläufe beginnen mit 0,5000, 0,5001, 0,5002. Der eine endet bei 0,5003, 0,5004. Der andere endet bei 0,5009, 0,5008. Beide [bisherigen Abweichungsmaße](#was-kurze-begegnungen-zeigen) ergeben in beiden Fällen null. Doch im letzten Schritt steigt ein Wert und der andere fällt. Hilft der Sinneskanal, die Richtung vorherzusagen?

**[Eine Prognose beim zweiten Messwert](src/StressTrends.cs).** Die Änderung von Messwert 1 zu 2 dient zur Vorhersage der Änderung von 4 zu 5. Kein Messwert geht in beide Differenzen ein. Bei konstantem Verlauf würde eine Störung nur bei Messwert 2 bei benachbarten Differenzen automatisch entgegengesetzte Vorzeichen erzeugen. Die getrennten Intervalle vermeiden diesen Effekt.

Das Grundmodell schätzt die letzte Änderung je Kanal aus dem Ausgangswert. Wir rechnen dessen linearen Beitrag aus beiden Änderungen heraus. Dann schätzen wir eine gemeinsame Steigung über die Kanäle und eine eigene für den aktuellen Kanal. Mindestens zwei Kanäle benötigen unabhängige Variation der ersten Änderung, mindestens eine Gewichtseinheit und einen effektiven Stichprobenumfang von mindestens sechs. Die Mischung lernt aus früheren Fehlern im jeweiligen Kanal drei nichtnegative Gewichte mit Summe eins. Ein kleiner Strafterm für die beiden Steigungsgewichte skaliert mit den quadratischen Abständen zum Grundmodell. Nach jeder bestätigten Folge von fünf Messungen bleiben 97 % des bisherigen Gewichts erhalten. [Unabhängige Rechnungen](tests/StressTrendChecks.cs) lösen alle drei Regressionen erneut und prüfen, ob eine zulässige Gewichtsänderung die Anpassung verbessern könnte.

**[Künstliche Folgen](tests/StressTrendStudy.cs).** Beide früheren Abweichungsmaße ergeben immer null. Der erste Schritt beträgt ±0,0001. Der letzte enthält einen kanalabhängigen Versatz, einen linearen Anfangseffekt, Rauschen und den Zusammenhang aus der Tabelle. Nach 256 Begegnungen wechseln die Anfangswerte von 0,42 und 0,58 auf 0,32 und 0,68. Jede Zeile zeigt den mittleren quadratischen Fehler in Einheiten von 10⁻⁸ für 32 × 128 neue Prognosen bei fortlaufendem Lernen. Die letzte Spalte vertauscht die ersten Änderungen innerhalb von Kanal, Ausgangswert und Phase. Die letzten Änderungen bleiben gleich.

| Zusammenhang | Ausgangswert | Gemeinsam | Je Kanal | Mischung | Mischung nach Vertauschen |
|---|---:|---:|---:|---:|---:|
| Beide Steigungen +1 | 1,09389 | 0,01457 | 0,01480 | 0,01503 | 1,11379 |
| Steigungen +1 und −1 | 1,09732 | 1,12797 | 0,01480 | 0,01516 | 1,11337 |
| Entgegengesetzte Steigungen wechseln das Vorzeichen | 1,09908 | 1,12555 | 0,65412 | 0,60967 | 1,11385 |
| Entgegengesetzte Steigungen fallen weg | 0,02688 | 0,02944 | 0,17471 | 0,11211 | 0,02930 |
| Beide Steigungen null | 0,01434 | 0,01457 | 0,01480 | 0,01456 | 0,01456 |

Bei entgegengesetzten Steigungen schlug die Mischung in allen 32 Durchläufen die gemeinsame Steigung. Bei gleichem Zusammenhang in beiden Kanälen war die gemeinsame Steigung besser. Nach dem Vorzeichenwechsel erhöhte die Mischung zunächst den Fehler gegenüber dem Grundmodell. Fiel der Zusammenhang weg, blieb ihr mittlerer Fehler über alle neuen Begegnungen mehr als viermal so hoch wie beim Grundmodell. Die [Anzeige](src/CareReading.cs) zeigt beide Änderungen und bei ausreichender Datenlage die frühere Prognose mit den bisherigen Fehlern. Nur vollständige, bestätigte Begegnungen trainieren dieses Sitzungsmodell. Es beeinflusst weder Stimmung noch Pflege oder Entscheidungen.

**Grenzen.** [Alex’ Übertragung von Größenverhältnissen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte den Wechsel der Ausgangswerte an. Bei [Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) wurden Corticosteronmetaboliten im Kot gemessen. In einer [Studie an Staren](https://www.sciencedirect.com/science/article/abs/pii/S0031938416301500) korrelierten Verhaltensmaße und Herzfrequenzmaße bei neuen Gegenständen nicht. Unsere fünf Simulationsschritte und die Steigungen sind Modellannahmen. Daraus lässt sich weder ein Hormonwert noch ein erlebtes Gefühl ableiten.

## Das Wort oder die Pause

Auf eine kurze Pause folgt immer X, auf eine lange immer Y. Nach X meldet der Bilddetektor häufig dasselbe Ergebnis wie zuvor, nach Y wechselt es. Beide Wörter kamen schon nach Treffern und nach Fehlschlägen vor. Alle vier Gruppen im [bisherigen Vergleich](#wenn-ein-vertrautes-wort-einen-wechsel-ankündigt) sind besetzt. Was passiert, wenn X zum ersten Mal nach einer langen Pause kommt?

**Der Vergleich.** Der [Beobachter](src/SightIntervals.cs) misst den Abstand zwischen zwei auswertbaren Sprachaufnahmen. Für vorangegangene Treffer und Fehlschläge lernt er getrennt einen linearen Trend im Logarithmus des Abstands. Er rechnet diesen Trend sowohl aus dem Detektorergebnis als auch aus dem Kennzeichen für das aktuelle Wort heraus. Bleibt in einer Gruppe keine Streuung des Wortmerkmals übrig, lässt sich die zusätzliche Wechselwirkung nicht schätzen. Die [Anzeige](src/CareReading.cs) zählt die auswertbaren Vergleiche getrennt. Nichtlineare Zusammenhänge können unentdeckt bleiben.

Die [Prognosen](src/SightContinuity.cs) gehen vom selben Kontext und derselben Bildfolge aus. Das bisherige Modell ergänzt die Wechselwirkung zwischen Wort und vorigem Ergebnis. Das Zeitmodell ergänzt den Abstand. Die nächste Spalte ergänzt das Zeitmodell um die verbleibende Wechselwirkung. Die Mischung gewichtet die bisherige und diese letzte Prognose nach ihren früheren Fehlern. Der Logarithmus des Gewichtsverhältnisses zugunsten der letzten Prognose ist die doppelte abgezinste Summe der quadratischen Fehlerdifferenzen (alt minus neu). Das Gewicht halbiert sich nach 32 abgeschlossenen Übergängen. Das Modell lernt auch in der zweiten Hälfte nach jeder Prognose weiter.

**[Künstliche Folgen](tests/SightIntervalStudy.cs).** In jedem Paar steht neben X oder Y ein neues Wort. Nach 160 Paaren wechselt das vertraute Wort für weitere 160 Paare vom ersten auf den zweiten Platz. Die ersten drei Zeilen beginnen mit X nach 12 Sekunden und Y nach 48. In Zeile zwei und drei variieren die Abstände danach unabhängig vom Wort, in den übrigen vier von Anfang an. Die Wiederholungswahrscheinlichkeit liegt je nach Bedingung für X oder einen kurzen Abstand bei 80 %, für Y oder einen langen bei 20 %. Wenn beides zählt, gilt der Mittelwert. Pro Zeile stehen 5.120 Prognosen aus der zweiten Hälfte von 32 Durchläufen. Kleinere mittlere quadratische Fehler sind besser.

| Muster | Bisher | Zeit | Zeit mit Wechselwirkung | Mischung |
|---|---:|---:|---:|---:|
| Immer gekoppelt | 0,18501 | 0,18510 | 0,18510 | 0,18482 |
| Getrennt, Zeit zählt | 0,25943 | 0,17787 | 0,17794 | 0,18040 |
| Getrennt, Wort zählt | 0,18501 | 0,24896 | 0,19969 | 0,18769 |
| Durchgehend Zeit | 0,25599 | 0,17624 | 0,17632 | 0,17650 |
| Durchgehend Wort | 0,18501 | 0,24457 | 0,18599 | 0,18527 |
| Durchgehend beides | 0,24553 | 0,24400 | 0,23369 | 0,23568 |
| Unabhängige Ergebnisse | 0,25607 | 0,25610 | 0,25613 | 0,25608 |

Bei fester Kopplung ließ sich der Wortbeitrag in **0 von 5.120** Fällen trennen. Als nach der Trennung der Abstand entscheidend war, schnitt die Mischung in allen 32 Durchläufen besser ab als das bisherige Modell. Blieb das Wort entscheidend, gelang das in keinem Durchlauf. Dann sank der Mehrfehler von 0,01714 in den ersten 16 Paaren auf 0,00053 in den letzten 80. Nach Vertauschen der Wörter bei gleicher Position, gleichem Abstand und gleichem aktuellem Ergebnis änderte die zusätzliche Wechselwirkung den mittleren Fehler in jeder Zeile um weniger als 0,0003. [Unabhängige Matrixrechnungen](tests/SightIntervalChecks.cs) prüfen die laufende Schätzung. Die neuen Werte gelten nur für diese Sitzung und steuern keine Handlung.

**Grenzen.** [Pepperberg (1988)](https://pubmed.ncbi.nlm.nih.gov/16812572/) prüfte Alex’ Urteile über Gleichheit und Unterschiede an neuen Objektpaaren. Davon übernehmen wir die Idee, die Paarungen zu wechseln. Bei [Tauben](https://pubmed.ncbi.nlm.nih.gov/6842137/) stieg die Genauigkeit bei längeren Pausen, während der Zusammenhang aufeinanderfolgender Entscheidungen keine messbare Abhängigkeit von der Pausenlänge zeigte. Zeiten, Wahrscheinlichkeiten und Gewichte sind Modellannahmen. Ein vorhergesagtes Detektorsignal belegt kein Wortverständnis.

## Was kurze Begegnungen zeigen

Bei den Stresswerten 0,50, 0,56, 0,50, 0,44 und 0,50 ergibt die [Auswertung aller fünf Werte](#was-zwischen-zwei-gleichen-stresswerten-geschah) null. In den ersten drei Messungen liegt der mittlere Wert um 0,06 über dem Mittel der Randwerte. Diesen Anstieg können wir auch beobachten, wenn die Begegnung nach der dritten Messung endet.

**[Zwei unabhängige Prognosen](src/StressCourse.cs).** Die erste Körpermessung legt beide Prognosen fest. Jede führt eigene Statistiken nach dem unten beschriebenen Verfahren. Bei drei oder vier Messungen aktualisiert ein bestätigtes Ergebnis nur die kurze Prognose. Ab fünf Messungen zählt es einmal pro Modell. Ein fehlender Schritt macht die Messreihe ungültig. Die [Anzeige](src/CareReading.cs) wartet auf die Bestätigung und datiert jedes Ergebnis auf seinen letzten Messwert. Sie verbindet keine getrennten Begegnungen. Nur diese beiden Modelle verwenden die bei der Auswahl festgehaltene Reizstärke ohne zusätzlichen Abschlag für die Wartezeit. Beide lassen Jakos Entscheidungen unberührt.

**Wie ein Zusammenhang entsteht oder verschwindet.** Im [simulierten Vergleich](tests/EarlyCourseStudy.cs) stand ein Hinweis für eine positive, der andere für eine negative Abweichung. Die Übereinstimmung betrug in den ersten beiden Zeilen 80 %, sonst 50 %. In der Zeile „Verdeckt“ dauerten passende Begegnungen mit 20 % Wahrscheinlichkeit an, unpassende mit 80 %. Bei langen Begegnungen waren somit 50 % Übereinstimmung zu erwarten. In der Zeile „Scheinbar“ lagen die Fortsetzungswahrscheinlichkeiten bei 90 % und 10 %. In der langen Teilmenge waren also 90 % Übereinstimmung zu erwarten, obwohl der Hinweis insgesamt nur Zufallsniveau erreichte. In den anderen Zeilen war die Fortsetzung unabhängig.

**Mittlerer quadratischer Fehler für dieselben drei Werte.** Je Zeile folgten in 32 neuen simulierten Läufen auf 256 Begegnungen weitere 128 mit anderen Ausgangswerten. Alle 4.096 Prognosen wurden vor dem jeweiligen Lernschritt bewertet. Die Ausgangswerte wechselten von 0,42 und 0,58 auf 0,33 und 0,67. Bei langen Begegnungen hob eine entgegengesetzte Abweichung beim vierten Wert die erste auf. Die Auswertung aller fünf Werte ergab stets null.

| Muster | Nur Start | Alle Dreierfolgen | Nur lange | Gemischt | Dauergewicht |
| --- | ---: | ---: | ---: | ---: | ---: |
| Stabil | 0,001682 | 0,001127 | 0,001129 | 0,001143 | 0,001154 |
| Verdeckt | 0,001682 | 0,001127 | 0,001713 | 0,001155 | 0,001084 |
| Scheinbar | 0,001691 | 0,001706 | 0,002415 | 0,001718 | 0,001853 |
| Unabhängig | 0,001691 | 0,001706 | 0,001732 | 0,001739 | 0,001724 |

„Nur lange“ lernte die frühe Abweichung ausschließlich aus Begegnungen mit späterer fünfter Messung. „Gemischt“ verteilte die gleiche Anzahl pro Phase nach dem Zufallsprinzip. Das Dauergewicht multiplizierte bei allen Dreierfolgen 0,8 mit exp(−Dauer / 30) für 3 oder 35 simulierte Sekunden. Damit war der mittlere Fehler in der Zeile „Verdeckt“ am kleinsten. Bei beiden verzerrten Auswahlen schnitten alle Dreierfolgen in allen 32 Läufen besser ab als die langen allein. Bei einem unabhängigen Hinweis war der Startwert allein etwas besser. Unter drei Messungen bleibt der Verlauf unbekannt.

[Alex’ Übertragung auf neue Beispiele](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte den Wechsel der Ausgangswerte an. Eine [Studie an Graupapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) maß Corticosteronmetaboliten im Kot. [Forschung zu selektiven Ausfällen](https://pmc.ncbi.nlm.nih.gov/articles/PMC6114233/) behandelt ein statistisches Problem in einem anderen Kontext. Zeitfenster und Stresswerte sind Modellannahmen und erlauben keine hormonelle oder emotionale Diagnose.

## Was zwischen zwei gleichen Stresswerten geschah

Die Folge 0,40, 0,46, 0,46, 0,46, 0,40 endet beim Ausgangswert. Der [neue Beobachter](src/StressCourse.cs) erfasst trotzdem eine Abweichung von +0,06. Er zieht vom Mittel der drei inneren Messwerte das Mittel der beiden Randwerte ab. Ein gerader Verlauf ergibt null. Verschiedene Verläufe können denselben Wert ergeben.

**Wann das Modell lernt.** Nach einem auswertbaren Sinnesreiz und Jakos eigener Wahl legt der erste von fünf aufeinanderfolgenden [Körperschritten](src/Life.cs) die Prognose fest. Wir lesen die unveränderte Stressvariable der Simulation. Ein Schritt dauert eine simulierte Sekunde. Nur ein [bestätigtes Ergebnis](src/ReliefHistory.cs) mit allen fünf Messwerten zählt. Das schließt kurze Episoden aus und kann die Auswahl der Reize verzerren. Die [Anzeige](src/CareReading.cs) datiert den Wert auf Schritt fünf und vergleicht frühere Prognosefehler. Das Modell bleibt auf die Sitzung beschränkt und beeinflusst weder Stress noch Stimmung oder Aktionswahl.

**Beitrag des Reizes.** Die Grundrechnung passt eine Gerade an den ersten Messwert an. Ein zweites Modell ergänzt einen Indikator für den aktuellen Reiz und gewichtet das Quadrat seines Koeffizienten mit einem Strafgewicht von eins. Erklärt der Ausgangswert den Indikator vollständig, entfällt der Vergleich. Beide Gruppen benötigen ein Gesamtgewicht von mindestens eins und einen effektiven Stichprobenumfang von mindestens sechs. Sobald auch genügend frühere Prognosen vorliegen, bestimmen deren Fehler das Mischgewicht zwischen null und eins. Die Anzeige nennt für diesen Reiz die Wurzel des mittleren quadratischen Fehlers. Pro gültigem Abschluss bleiben 97 % des bisherigen Gewichts erhalten. Zusätzliche Kamerabilder zählen nicht.

**[Übertragung auf neue Ausgangswerte](tests/StressCourseChecks.cs).** In 32 neuen simulierten Folgen je Zeile wechselten die Ausgangswerte von 0,41 und 0,59 auf 0,32 und 0,68. Der Reiz sagte mit 75 % Wahrscheinlichkeit voraus, auf welcher Seite von 0,5 der Start lag. Die beiden Randwerte waren immer gleich. Die Mitte enthielt einen linearen Anfangseffekt, Rauschen und je nach Bedingung eine reizabhängige Abweichung von ±0,04. Jede Zeile zeigt den mittleren quadratischen Fehler von 4.096 Prognosen nach dem Wechsel. Das Lernen lief weiter.

| Muster | Nur Ausgangswert | Gelernte Mischung | Läufe mit kleinerem Fehler |
| --- | ---: | ---: | ---: |
| Stabiler Zusammenhang | 0,001269 | 0,000091 | 32/32 |
| Zusammenhang kehrt sich um | 0,001448 | 0,000927 | 32/32 |
| Zusammenhang verschwindet | 0,000139 | 0,000196 | 3/32 |
| Nur Ausgangswert | 0,000049 | 0,000049 | 6/32 |
| Unabhängige Abweichung | 0,001721 | 0,001736 | 4/32 |

Nach der Umkehr lag der Fehler der Mischung in den ersten acht neuen Episoden um 0,001289 höher und in den letzten 64 um 0,001072 niedriger. Verschwand der Zusammenhang ganz, erhöhte der alte Hinweis im Mittel den Fehler. Bei 4 und 40 Hz blieben Prognosen und gespeichertes sensorisches Gedächtnis auch bei mehrfach gemeldeten Werten identisch.

**Forschung.** [Alex’ Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivierten den Test mit neuen Beispielen. Eine [Studie an Graupapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) untersuchte Gefiederschäden und die Ausscheidung von Corticosteronmetaboliten. Eine [Studie an Zebrafinken](https://pmc.ncbi.nlm.nih.gov/articles/PMC11193425/) verfolgte Veränderungen der Metaboliten über Stunden. Keine der Arbeiten kalibriert diesen Modellwert. Er belegt weder einen Hormonspiegel noch ein Gefühl oder die Ursache der Veränderung.

## Wenn ein vertrautes Wort einen Wechsel ankündigt

Hilft ein vertrauter Laut vorherzusagen, **ob sich der letzte visuelle Befund wiederholt**, auch wenn er wenig darüber verrät, was zu sehen sein wird? Wir verwendeten synthetische Wortkennungen und einen Detektor. X begleitete meistens eine Wiederholung, Y einen Wechsel. Nach der ersten Hälfte rückte das vertraute Wort von der ersten an die zweite Stelle. Jedes Begleitwort war neu.

**[Was der Beobachter lernt](src/SightContinuity.cs).** Bei geeigneten [Wortpaaren](src/SoloVision.cs) gruppiert das Modell die bisherigen Übergänge nach dem vertrauten Wort (dieses oder andere) und dem vorigen Detektorergebnis (Treffer oder kein Treffer). Dieses Ergebnis stammt aus dem vorigen geeigneten Paar für diesen Detektor, auch bei einem anderen Wort. Beide Positionen zählen. Mit den vier Gruppen lässt sich ein gemeinsames Muster von getrennten Einflüssen unterscheiden. Ein Treffer bedeutet, dass der Detektor seine Klasse meldete. Auch ein negativer Befund erfordert eine verwertbare Beobachtung.

Für jede Wortgruppe ziehen wir die Trefferquote nach einem negativen Befund von der Quote nach einem Treffer ab. *D* ist die Differenz der beiden Kontraste, das aktuelle Wort zuerst. *S* ist die Summe der vier Kehrwerte der Gruppengewichte, *n* das Gewicht der aktuell passenden Gruppe. Nach einem Treffer beträgt die Korrektur *d* = *D* / [*nS*(1 + *S*)], nach einem negativen Befund hat sie das umgekehrte Vorzeichen. Bei einem Gewicht unter 10⁻⁸ in einer Gruppe entfällt sie. Eine [unabhängige Rechnung](tests/SightBindingChecks.cs) ergibt denselben Wert aus der Differenz zweier Regressionen. Die erste enthält eine Wechselwirkung mit Strafgewicht eins, die zweite nur additive Terme.

Die bisherige Prognose berücksichtigt schon Wortkontext und visuelle Reihenfolge. Aus früheren Fehlern lernt der Detektor, wie viel der Korrektur er übernehmen kann. Das Gewicht ergibt sich aus der gewichteten Summe von *d* mal dem bisherigen Prognosefehler, geteilt durch eins plus die gewichtete Summe von *d*². Gewicht und Wahrscheinlichkeit bleiben zwischen null und eins. Nach 32 abgeschlossenen Übergängen halbiert sich der Beitrag älterer Beobachtungen. Die Prognose steht bei der Worterkennung fest. Ausstehende und unklare Ergebnisse unterbrechen die Folge. Eine neue Kameraserie beginnt mit einer neuen Schätzung. Die [Anzeige](src/CareReading.cs) zählt jedes Sprachfenster einmal und vergleicht dieselben Fenster. Die Ergänzung speichert nur Statistiken der Sitzung und löst keine Reaktion aus.

**[Übertragung](tests/SightBindingChecks.cs).** Auf acht Vorläufe folgten 32 neue Zufallsfolgen mit je 320 Paaren. Jede Zeile zeigt den mittleren quadratischen Fehler für 5.120 Prognosen an zweiter Stelle. Das Lernen ging dabei weiter. Die letzte Spalte zeigt die Fehleränderung durch die Wechselwirkung, nachdem wir Wortkennungen innerhalb derselben Position und desselben Ergebnisses vertauscht hatten. Die gesamte Detektorfolge und die Trefferzahlen je Wort blieben erhalten. Negative Änderungen bedeuten geringere Fehler.

| Simuliertes Muster | Bisher | Mit Wechselwirkung | Läufe mit kleinerem Fehler | Änderung nach dem Mischen |
|---|---:|---:|---:|---:|
| X wiederholt, Y wechselt | 0,246098 | 0,185185 | 32/32 | −0,000010 |
| Umkehr der Beziehung | 0,244268 | 0,224389 | 32/32 | +0,000100 |
| Danach zählt nur das Wort | 0,168303 | 0,171833 | 1/32 | +0,000021 |
| Nur das Wort | 0,165073 | 0,165070 | 6/32 | −0,000026 |
| Nur der vorige Befund | 0,179929 | 0,179995 | 2/32 | +0,000022 |
| Getrennte additive Beiträge | 0,220234 | 0,220305 | 2/32 | +0,000084 |
| Unabhängig | 0,255976 | 0,256039 | 6/32 | +0,000016 |

Die Regel für Wiederholung oder Wechsel galt mit Wahrscheinlichkeit 0,8. Beim Wort allein betrug die Trefferwahrscheinlichkeit für X 0,8 und für Y 0,2. Beim vorigen Befund allein lag die Wahrscheinlichkeit einer Wiederholung bei 0,8. Im unabhängigen Fall betrug die Trefferwahrscheinlichkeit 0,5. Im additiven Fall kamen zu 0,2 jeweils 0,3 für X und für einen vorigen Treffer hinzu. Bei erhaltener Beziehung sank der Fehler im ersten Paar an neuer Position im Mittel um 0,054731. **Nach der Umkehr schadete die Erfahrung zunächst.** Gegenüber der bisherigen Prognose stieg der Fehler in den ersten 16 Paaren um 0,069339 und sank in den letzten 80 um 0,046362.

[Alex’ Vergleiche mit unbekannten Objekten](https://pubmed.ncbi.nlm.nih.gov/16812572/) gaben den Anstoß zur Frage nach der Übertragung. [Messungen an Krähen](https://pubmed.ncbi.nlm.nih.gov/27864088/) betreffen audiovisuelle Verknüpfungen bei einer anderen Art. Lernregel, Abklingen und Strafgewicht sind Modellannahmen. Die Vorhersage eines binären Detektorergebnisses belegt kein Verständnis eines Wortes oder der Begriffe gleich und verschieden.

## Wenn sich Entlastung und Belastung ausgleichen

Die Ermüdung sinkt von 0,8 auf 0,2, während der Stresskanal von 0,2 auf 0,8 steigt. Beide quadrierten Werte ändern sich um 0,6. Die Nettoentlastung ist null, genau wie bei unveränderten Werten. Der [neue Beobachter](src/OpposedLoad.cs) misst den Anteil, der sich ausgleicht, hier 0,6. Das [Fenster](src/CareReading.cs) nennt auch die größte Zu- und Abnahme, sofern sie bei der angezeigten Genauigkeit eindeutig sind.

**Wie viel Ausgleich ist möglich?** Wir verwenden dieselben sechs [Bedürfniswerte](src/Brain.cs) wie bei der Entlastungsrechnung. In den Stresskanal geht auch die Gefiederempfindung ein. Wir addieren die Abnahmen der quadrierten Werte und getrennt davon die Zunahmen. Die kleinere Summe ergibt den Ausgleich. Zur Berechnung der Obergrenze ordnen wir die *k* größten quadrierten Anfangswerte der fallenden Gruppe zu. Damit maximieren wir zugleich den möglichen Rückgang und den Spielraum für die Zunahme der übrigen Werte. Wir wählen die beste Aufteilung für *k* von 1 bis 5. Die Suche über alle 64 Zuordnungen ergab bei jedem der [729 Anfangszustände](tests/OpposedLoadChecks.cs) dieselbe Obergrenze.

**Lernen aus früheren Fehlern.** Bei der Auswahl hält die [sensorische Spur](src/SensoryCircuit.cs) zwei Prognosen fest. Die erste begrenzt den bisherigen Mittelwert auf das aktuelle Maximum. Die zweite multipliziert das Maximum mit einem durch lineare Regression ohne Achsenabschnitt geschätzten Anteil. Frühere Fehler bestimmen die Mischung. Dieselbe Mischung gilt für die Vorgeschichte des aktuellen Reizes. Ein zweites gelerntes Gewicht bestimmt den Einfluss dieser reizspezifischen Schätzung. Für beide Gewichte teilen wir die gewichtete Summe der Produkte aus Prognosedifferenz und bisherigem Restfehler durch die gewichtete Summe der quadrierten Differenzen plus 0,0001 mal Gesamtgewicht. Die Gewichte liegen zwischen 0 und 1. In der ersten Version blieben nach jedem informativen Ergebnis 97 % des vorherigen Gewichts erhalten. Heute bestimmt [das Gewicht jedes Ergebnisses](#wenn-derselbe-reiz-wiederkehrt), wie schnell die Spur verblasst. Die Statistik gilt nur für die Sitzung.

**[Gleiche Nettobelastung](tests/OpposedLoadChecks.cs).** In 32 simulierten Folgen mit je 256 Episoden pro Zeile beträgt die Summe der Quadrate am Anfang und Ende jeweils drei. Ab Episode 129 tauschen die drei fallenden Werte ihre Rollen mit den übrigen drei. Die Tabelle zeigt den mittleren quadratischen Fehler der Episoden 129–256, insgesamt 4.096 Prognosen pro Zeile. Das Lernen läuft weiter. Werte unter 0,0000005 erscheinen gerundet als null.

| Was bestimmt den Ausgleich? | Mittelwert | Mittel je Reiz | Anteil geschätzt | Gelernte Basis | Mit Reiz |
|---|---:|---:|---:|---:|---:|
| Stets 35 % der Obergrenze | 0,035002 | 0,000972 | 0,000000 | 0,000000 | 0,000000 |
| Gleicher Anteil, Obergrenzen vertauscht | 0,035134 | 0,019065 | 0,000000 | 0,000000 | 0,000000 |
| Stets 0,6 | 0,000000 | 0,000000 | 0,020775 | 0,000000 | 0,000000 |
| Je nach Reiz 15 % oder 55 % | 0,214847 | 0,025665 | 0,196964 | 0,198212 | 0,002127 |
| Reizbeziehung kehrt sich um | 0,217044 | 0,128704 | 0,197102 | 0,198920 | 0,101915 |
| Unabhängiger Zufallsanteil | 0,085544 | 0,086854 | 0,066897 | 0,067537 | 0,068248 |

In der ersten Zeile verriet der Reiz, in welchem Bereich die Obergrenze lag. Schon dadurch half der reizspezifische Mittelwert. Ein gemeinsamer Anteil erklärte das Ergebnis auch nach dem Tausch der Bereiche. Bei unabhängigen Anteilen erhöhte der Reiz den mittleren Fehler. Als sich die Reizbeziehung umkehrte, betrug die Fehlerdifferenz in den ersten acht neuen Episoden im Mittel +0,365306 und in den letzten 64 noch −0,191942.

[Alex’ Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) regten die Prüfung einer Beziehung an neuen Beispielen an. [Messungen an Zebrafinken](https://pmc.ncbi.nlm.nih.gov/articles/PMC5464363/) zeigen Fehlersignale beim Gesang. Keine dieser Arbeiten misst diesen Ausgleich oder liefert die Parameter. Aus den beiden Endpunkten lassen sich weder der Verlauf noch eine empfundene Emotion ableiten. Bei 4 und 40 Hz und wiederholten Meldungen blieben die gespeicherten Sinnes- und Affektdaten sowie die gewählte Handlung unverändert.

## Was die letzte Sichtung vorhersagt

Wenn ein Detektor meist sein letztes Ergebnis wiederholt, wie viel trägt dann das gehörte Wort zur Prognose bei? [Alex’ Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) regen dazu an, dieselbe Beziehung an neuen Beispielen zu prüfen. In einem [Versuch mit Tauben](https://pmc.ncbi.nlm.nih.gov/articles/PMC11450055/) genügte vielen Tieren bei einer Abfolge von Reizen der letzte Reiz zur Entscheidung. Arten und Aufgaben unterscheiden sich. Hier geht es um ein einziges binäres Detektorergebnis.

**[Was der Beobachter lernt](src/SightContinuity.cs).** Bei einem vertrauten Wort mit einem neuen Begleitwort nutzt das [Wortmodell](src/SoloVision.cs) die verfügbare Vorgeschichte dieser Position. Eine zweite Schätzung je Detektor lässt Wort und Position außer Acht. Sie vergleicht die allgemeine Trefferquote mit der Quote nach dem letzten auswertbaren Ergebnis, einem Treffer oder einem Ausbleiben. Beide nutzen dieselben Übergänge. Jede Quote beträgt (gewichtete Treffer + 0,5) / (Gewicht + 1). Die Differenz *d* bleibt null, bis beide Ausgangszustände vorliegen.

Für frühere Kontextprognosen *p* und Ergebnisse *y* teilen wir die gewichtete Summe von *d* × (*y* − *p*) durch eins plus die gewichtete Summe von *d*². Mit diesem Faktor multiplizieren wir die neue Differenz und addieren sie zur Kontextprognose. Faktor und Prognose liegen zwischen 0 und 1. Das Gewicht jedes Beitrags halbiert sich nach 32 abgeschlossenen Übergängen. Alle Einstellungen sind Modellannahmen.

**[Synthetischer Vergleich](tests/SightContinuityChecks.cs).** Nach einem Vorversuch mit 90 % Zuverlässigkeit werteten wir pro Zeile die Begegnungen 161–320 in 32 Läufen mit neuen Zufallsfolgen aus. In jedem Paar steht X oder Y an erster oder zweiter Stelle neben einem neuen Begleitwort. Mit 80 % Wahrscheinlichkeit wiederholt sich das Ergebnis, wechselt oder folgt dem Worthinweis (X vorne oder Y hinten sagt einen Treffer voraus). Bei unabhängigen Ergebnissen sind beide Ausgänge gleich wahrscheinlich. Für beide Hinweise zusammen mitteln wir die Wahrscheinlichkeiten aus Wiederholung und Wort. In den letzten beiden Zeilen wechselt die Regel zur Hälfte. Die Tabelle zeigt mittlere quadratische Fehler über je 5.120 Prognosen.

| Muster | Wortkontext | Häufigkeit | Letztes Ergebnis | Kombiniert | Besser als Kontext / 32 |
|---|---:|---:|---:|---:|---:|
| Wiederholung | 0,239825 | 0,245309 | 0,160254 | 0,173726 | 32 |
| Wechsel | 0,253551 | 0,254697 | 0,159646 | 0,166323 | 32 |
| Wort und Position | 0,160772 | 0,252137 | 0,254879 | 0,160791 | 2 |
| Unabhängig | 0,253710 | 0,253469 | 0,256212 | 0,253904 | 1 |
| Beide Hinweise | 0,234783 | 0,251297 | 0,231437 | 0,221470 | 32 |
| Wiederholung → Wort | 0,191217 | 0,253078 | 0,267354 | 0,196119 | 3 |
| Wort → Wiederholung | 0,248376 | 0,244402 | 0,174341 | 0,202502 | 32 |

**Kontrolle der Reihenfolge.** Wir mischten die Ergebnisse für jedes Wort, jede Position und jede Hälfte getrennt. Wortfolge und Trefferzahlen blieben erhalten. Bei beiden Hinweisen sank der Vorteil gegenüber dem Kontext von 0,013313 auf 0,000119. Nach dem Wechsel von Wiederholung zum Worthinweis schadete das alte Muster zunächst. Der zusätzliche Fehler betrug in den ersten 16 Begegnungen im Mittel 0,031688 und in den letzten 80 noch 0,000179.

Das [Fenster](src/CareReading.cs) gewichtet jeden Sprachabschnitt gleich. Die Prognosen stehen vor dem Ergebnis fest. Ein ausstehendes oder ungewisses Ergebnis unterbricht die Folge für diesen Detektor. Späte Antworten können die eigene Prognose bewerten, aber kein neueres Ergebnis ersetzen. Eine neue Kameraserie setzt den Beobachter zurück. Er speichert keine Aufnahmen oder Gewichte über die Sitzung hinaus und steuert weder Sprache noch Bewegung. Aus den Vergleichen lässt sich kein Wortverständnis ableiten.

## Wenn zwei Veränderungen einen Messpunkt teilen

Die Belastung sinkt von 0,8 auf 0,2 und steigt dann auf 0,6. Folgt auf Erleichterung häufig Unbehagen? Schon der mittlere Messwert kann diesen Eindruck erzeugen. Er geht mit einem Minuszeichen in die erste Differenz und mit einem Pluszeichen in die nächste ein. Selbst bei unabhängigen Werten gleicher Varianz beträgt die Korrelation benachbarter Rohdifferenzen −0,5.

**Was der Beobachter lernt.** Nach der Wahl erhält die [sensorische Spur](src/SensoryCircuit.cs) die sechs Ausgangswerte der [Körperberechnung](src/Brain.cs). Die Summe ihrer Quadrate ergibt die Anfangslast. Wie im affektiven Gedächtnis begrenzt der hyperbolische Tangens die vorzeichenbehaftete Abnahme der Last. Positive Werte stehen im Modell für Erleichterung. Das vorherige Ergebnis muss schon vor Beginn des neuen Reizes vorliegen, auch wenn dessen Bestätigung später eintrifft.

Für jeden Reiz nutzen [fünf Vorhersagen](src/ReliefHistory.cs) dieselben Episoden. Die erste verwendet den Mittelwert. Drei lineare Modelle nutzen das vorherige Ergebnis, die Anfangslast oder beides. Die fünfte lernt, wie weit sie von der Vorhersage aus der Anfangslast zur gemeinsamen Vorhersage gehen soll. Für jede frühere Prognose bezeichnet *d* die gemeinsame Prognose abzüglich der Startprognose und *e* das Ergebnis abzüglich der Startprognose. Der Anteil ist das gewichtete Mittel von *d × e* geteilt durch das um 0,0001 erhöhte gewichtete Mittel von *d²*, begrenzt auf [0, 1]. Jede Aktualisierung nutzt das sensorische Gewicht der Episode und behält 97 % der früheren Gewichte. Auch die Steigungen werden mit 0,0001 regularisiert.

**[Simulation](tests/ReliefHistoryChecks.cs).** In 32 Durchläufen je Zeile werteten wir die letzten 128 von 256 Änderungen fortlaufend aus. Die Last folgte 0,5 + 0,3 cos(θ). Der Winkel wurde unabhängig gezogen oder je Durchlauf in festen Schritten von 0,45 bis 1,35 Radiant erhöht. In der letzten Zeile wechselte er ab der Hälfte zufällig. Die fünf Fehler sind mittlere quadratische Fehler über 4.096 Vorhersagen. Die letzte Spalte zeigt den mittleren gelernten Anteil.

| Belastungsverlauf | Mittel | Voriges Ergebnis | Anfang | Beide | Gelernt | Anteil |
|---|---:|---:|---:|---:|---:|---:|
| Getrennte Zufallswerte | 0,083181 | 0,084322 | 0,040520 | 0,041118 | 0,040788 | 0,162 |
| Zufallswerte, gemeinsamer Messpunkt | 0,082673 | 0,061642 | 0,040823 | 0,041393 | 0,041087 | 0,151 |
| Gleichmäßige Schwingung | 0,035448 | 0,025812 | 0,026964 | 0,000009 | 0,000009 | 1,000 |
| Schwingung, dann Zufallswerte | 0,083027 | 0,069805 | 0,043551 | 0,049154 | 0,047099 | 0,418 |

Bei Zufallswerten mit gemeinsamem Messpunkt schlug das vorige Ergebnis den Mittelwert in allen 32 Durchläufen. Als Ergänzung zur Anfangslast half es nur dreimal. Der gelernte Anteil verringerte den mittleren Nachteil, blieb aber hinter der Anfangslast allein zurück. Als die Schwingung endete, schlug die adaptive Prognose in allen 32 Durchläufen das gemeinsame Modell und nur einmal die Startprognose.

Das [Beobachtungsfenster](src/CareReading.cs) zeigt bis zu fünf Sekunden lang die letzte adaptive Prognose, den Messwert und den absoluten Fehler. Die typischen Fehler sind Wurzeln der gewichteten mittleren Fehlerquadrate **früherer** Prognosen. Modell und Fehlerverlauf benötigen jeweils eine effektive Stichprobengröße von sechs und ein Gewicht von mindestens eins. Fehlende Ergebnisse unterbrechen die Folge. Das Löschen der sensorischen Spur entfernt die Modelle. Bei 4 und 40 Hz mit Mehrfachmeldungen blieb der gespeicherte sensorische Schaltkreis gleich. Der Beobachter steuert weder Stimmung noch Handlungen.

**Einordnung.** [Messungen an Zebrafinken](https://pmc.ncbi.nlm.nih.gov/articles/PMC5464363/) zeigen Fehlersignale, deren Stärke von der Wahrscheinlichkeit verzerrter Gesangsrückmeldung abhing. [Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) betrafen relative Größe in neuen Situationen. Die Studien regen Fragen zu Erwartung und Übertragung an. Sie liefern keine Messwerte zur Erleichterung bei Graupapageien. Alle Parameter sind Modellannahmen.

## Was sich auf ein anderes Wort übertragen lässt

Bei Wort X passt ein visueller Detektor plötzlich nicht mehr zum vertrauten Muster. Wird damit auch seine nächste Meldung bei Wort Y schwerer vorherzusagen? Der [frühere Vergleich](#wenn-ein-vertrauter-hinweis-nachlässt) betrachtete jedes Wort an jeder Position einzeln.

Der [neue Beobachter](src/SightBackground.cs) vergleicht die bisherige Wortprognose mit sieben festen Häufigkeiten von 1/8 bis 7/8. Zur **gemeinsamen** Schätzung tragen alle geeigneten Wörter für denselben Detektor bei. Eine zweite Schätzung lernt **für jedes Wort und jede Position**, wie viel dieses gemeinsame Wissen hilft. Beide Prognosen stehen [vor dem visuellen Ergebnis fest](src/SoloVision.cs). Die [Anzeige](src/CareReading.cs) zeigt mittlere quadratische Fehler. Keine Prognose steuert Sprache oder Bewegung.

**[Übertragungsversuch](tests/SightBackgroundChecks.cs).** In 48 künstlichen Reihen standen X und Y jeweils an beiden Positionen, stets neben einem neuen Begleitwort. Anfangs meldete der Detektor mit 5 % Ausnahmen das Gegenteil seines vorletzten Ergebnisses für dasselbe Wort an derselben Position. Bei den Begegnungen 161–224 kam nur X vor. Die Treffer waren unabhängig und hatten eine Wahrscheinlichkeit von 25 %. Dann kehrte Y allein zurück. Wir werteten alle 96 Rückkehrfälle pro Reihe aus. Kleinere Fehler sind besser.

| Was geschah bei Y? | Bisher | Gleicher Filter getrennt | Gemeinsam | Je zur Hälfte | Erlerntes Gewicht |
|---|---:|---:|---:|---:|---:|
| 25 % wie X | 0,226888 | 0,225633 | 0,200702 | 0,209969 | 0,206943 |
| Altes Muster | 0,058280 | 0,058818 | 0,061008 | 0,059260 | 0,059263 |
| 75 % | 0,228434 | 0,226989 | 0,219733 | 0,222620 | 0,222496 |

Bei der ersten Rückkehr von Y waren die Prognosen für alle drei möglichen Fortsetzungen in jeder Reihe identisch. Wechselte Y ebenfalls auf 25 %, sank der Fehler der ersten acht Rückkehrfälle durch die gemeinsame Schätzung von 0,327399 auf 0,229928. Behielt Y sein Muster, stieg er von 0,067818 auf 0,092475. Das für Wort und Position erlernte Gewicht senkte diesen Fehler auf 0,075808. **Ein Nachteil blieb.**

In 48 weiteren Reihen wechselten die Ausgangsmuster, die Häufigkeit von 25 % oder 75 % und die Dauer der Abwesenheit von Y mit 24, 40 oder 80 Begegnungen. Bei gleicher neuer Häufigkeit war die gemeinsame Schätzung in allen 48 Reihen besser als die bisherige. Bei unverändertem Y war sie in 47 schlechter. Blieben beide Muster durchgehend stabil, stieg der Fehler im ersten Versuch in allen 48 Reihen.

**Zeitvergleich.** Kamen beide Wörter durchgehend vor und wechselten bei Begegnung 161 auf 25 %, erreichte die gemeinsame Schätzung in den letzten 160 Fällen einen Fehler von 0,210192. Mit den nachträglich gemittelten Gewichten für dieselben Fälle waren es 0,196090. Dieser Vergleich nutzt zukünftige Informationen. Unter manchen Bedingungen hilft das Zusammenlegen. Ob der Zeitpunkt der Anpassung gut gewählt ist, bleibt offen.

**Modellannahmen.** Nach jedem klaren Ergebnis erhalten die Kandidaten Gewicht entsprechend der Wahrscheinlichkeit, die sie dem Ergebnis gegeben hatten. Die gemeinsame Schätzung beginnt allein mit der Wortprognose. Nach jeder Aktualisierung geht 1/64 des Gewichts an eine Vorverteilung mit 7/8 für die Wortprognose, 1/16 für gleiche Chancen und je 1/96 für die übrigen Raten. Der lokale Vergleich beginnt gleichgewichtet und verwendet denselben Erneuerungsanteil. Die neuen Gewichte gelten für eine Kameraserie. Unklare Bilder zählen nicht. Verspätete Ergebnisse können die ursprüngliche Prognose bewerten, ohne jüngere Gewichte zu überschreiben.

[Alex’ Übertragung auf neue Beispiele](https://pubmed.ncbi.nlm.nih.gov/1935007/) und seine [Auswahl anhand kombinierter Merkmale](https://pubmed.ncbi.nlm.nih.gov/1395498/) gaben den Anstoß, den Kontext zu wechseln. Die Rechnung sagt ein simuliertes Detektorergebnis voraus. Sie belegt kein Wortverständnis.

## Was die Pause über die letzte Messung verrät

In einer Simulation änderten sich Stress und Müdigkeit nach einem Ton in dieselbe Richtung, beim Anblick eines Gesichts in entgegengesetzte Richtungen. Der Sinnesreiz sagte jedes Ergebnis richtig voraus. Eine zweite Regel schaffte das ebenfalls. Nach einer kurzen Pause blieb das letzte Verhältnis erhalten, nach einer langen kehrte es sich um. Wer Pause und Vorgeschichte einzeln prüfte, übersah diesen Zusammenhang.

Für jedes der 21 Paare von Körperwerten lernt der [Beobachter](src/BodyOrder.cs) nun auch, wie oft sich beide gleichsinnig oder gegensinnig ändern oder mindestens ein Wert konstant bleibt. Er berücksichtigt dabei die letzte Beziehung und die Zeit vom Abschluss der letzten Messung bis zum Reizbeginn gemeinsam. Für eine neue Dauer kann er ähnliche Zeitabstände nutzen. Fehlt bei bekannter Dauer die passende Vorgeschichte, meldet die Anzeige den fehlenden Vergleich.

Die vor dem Ergebnis gebildeten Prognosen erhalten für den Vergleich dasselbe Gewicht an Beobachtungen. Neben einem kleineren quadratischen Fehler braucht die Reizprognose auch jüngere Treffer, bei denen nur sie dem Ergebnis mehr als die Hälfte der Wahrscheinlichkeit gab. Ein Vorsprung zählt +1, ein Rückstand −1 und ein Gleichstand null. Jedes vergleichbare Ergebnis halbiert die früheren Beiträge. Die Summe muss über 1/256 liegen. Beide Zahlen sind Modellannahmen.

[16 Durchläufe pro Bedingung](tests/BodyJointChecks.cs) begannen mit je 160 Beobachtungen. Die nächsten 160 wurden jeweils vor der Aktualisierung ausgewertet. Jede Zelle zeigt **richtige / angezeigte Prognosen** unter diesen 2.560 späteren Beobachtungen. Bei 0/0 erschien keine Zuordnung zum Reiz.

| Was sagte das Verhältnis voraus? | Bisherige Prüfung | Mit Fehler der gemeinsamen Prognose | Zusätzlich mit eigenen Treffern |
|---|---|---|---|
| Beide Erklärungen durchgehend | 2560/2560 | 0/0 | 0/0 |
| Nur der Reiz nach unabhängiger Variation der Pausen | 2560/2560 | 2382/2382 | 2364/2364 |
| Nur die letzte Beziehung zusammen mit der Pause | 52/101 | 0/0 | 0/0 |
| Nach dem Wechsel keine der beiden Erklärungen | 57/108 | 6/12 | 6/12 |
| Der Reiz sagte das Gegenteil voraus | 1562/1594 | 1501/1501 | 1490/1490 |
| Pause und Vorgeschichte wurden erst später ebenso treffsicher | 2560/2560 | 2560/2560 | 494/494 |

In der letzten Zeile blieb die Reizprognose sicherer. Die letzte Prüfung ließ anfangs noch 289 von 320 Meldungen zu, in den letzten 320 Fällen keine. Als allein der Reiz verlässlich war, entfielen 196 richtige Meldungen. Bei der [Wiederholung](tests/BodyIntervalChecks.cs) mit 4 und 40 Hz und vier Abfragen pro Zeitpunkt bei 40 Hz blieb der Vergleich gleich.

[Alex’ Übertragung auf neue Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) gab den Anstoß, die Beispiele zu wechseln. In einer [Studie mit Tauben](https://pmc.ncbi.nlm.nih.gov/articles/PMC1790872/) hing die richtige Wahl sowohl vom gezeigten Muster als auch von der Wartezeit ab. Keine der Studien misst die hier simulierte Beziehung zwischen Stress und Müdigkeit. Der Beobachter begrenzt die Aussagen der Anzeige. Er kann weder eine emotionale Ursache belegen noch eine Entscheidung verändern.

## Wenn ein vertrauter Hinweis nachlässt

Im [Versuch zur Umkehr](#wenn-sich-ein-muster-umkehrt) blieb eine Frage offen. Als ein vertrautes Wort seine Vorhersagekraft für den visuellen Detektor verlor, schnitt das Umkehrmodell in 45 von 48 Läufen schlechter ab als die frühere Häufigkeitsschätzung. Erkennt der Beobachter diesen Fehler rechtzeitig?

Der [neue Vergleich](src/SightPolarity.cs) misst, wie viel quadratischen Fehler die ursprüngliche Umkehrprognose gegenüber einer konstanten Prognose von 50 % einspart. Für jedes Wort, jede Position und jeden Detektor speichert er zwei gewichtete Mittelwerte mit Halbwertszeiten von 4 und 64 Wortvorkommen. Ist der langsamere Mittelwert positiv und fällt der jüngste Vorteil unter die Hälfte dieses Werts, nähert sich eine zweite Schätzung der Marke von 50 %. Sie überschreitet diese Marke nie. Der Einfluss klingt über Lücken ab. Nur die ursprüngliche Prognose liefert die Fehler für die nächsten Schritte.

Beide Prognosen [stehen vor dem Ergebnis fest](src/SightTriples.cs). Bei älteren Speicherständen beginnt die Auswertung ohne nachträglich vergebene Punkte. Die [Anzeige](src/CareReading.cs) vergleicht die Fehler. Beide Schätzungen bleiben von Handlungen und Lautäußerungen getrennt.

**[Simulierte Folgen](tests/SightPolarityChecks.cs).** Die ersten elf Zeilen wiederholen den früheren Vergleich. Jede Zeile umfasst die Begegnungen 161–320 aus 48 Läufen, jeweils mit einem neuen Begleitwort. Die letzten vier Zeilen verwenden dieselben neuen Zufallsstartwerte. In den ersten drei dieser vier Reihen treten ab Begegnung 161 unabhängige Treffer mit einer Wahrscheinlichkeit von 50 %, 50 % oder 25 % auf. In der letzten Reihe ist das Signal nur bei den Begegnungen 81–160 zufällig. Ein kleinerer mittlerer quadratischer Fehler ist besser. Die letzte Spalte zählt die Läufe mit geringerem oder höherem Fehler als beim Umkehrmodell. Gleichstände bleiben außen vor.

| Muster | Nutzbar / klar | Häufigkeit | Umkehr | Angepasst | Gleichmäßig¹ | Niedriger / höher |
|---|---:|---:|---:|---:|---:|---:|
| Stabil | 7680/7680 | 0,070078 | 0,059244 | 0,061274 | 0,060375 | 0/48 |
| Eine Umkehr | 7680/7680 | 0,114178 | 0,106903 | 0,108393 | 0,108619 | 0/48 |
| Umkehr alle 40 | 7680/7680 | 0,223429 | 0,182023 | 0,182525 | 0,182207 | 2/46 |
| Unregelmäßige Umkehr | 7680/7680 | 0,215487 | 0,181123 | 0,181667 | 0,181334 | 1/47 |
| 16 Startregeln | 7680/7680 | 0,201045 | 0,181010 | 0,181590 | 0,181169 | 2/46 |
| Unabhängige Regeln | 7680/7680 | 0,163032 | 0,162680 | 0,163111 | 0,163204 | 11/37 |
| Signalverlust | 7680/7680 | 0,262841 | 0,264230 | 0,263336 | 0,262035 | 44/4 |
| Unabhängig 25 % | 7680/7680 | 0,200198 | 0,199807 | 0,200113 | 0,199769 | 14/34 |
| Unabhängig 50 % | 7680/7680 | 0,256188 | 0,254518 | 0,254517 | 0,254517 | 17/3 |
| Umkehr, 20 % fehlen | 3864/6097 | 0,233639 | 0,226357 | 0,226352 | 0,226357 | 17/31 |
| Umkehr, 50 % fehlen | 968/3822 | 0,246744 | 0,246751 | 0,246638 | 0,246680 | 23/16 |
| Verlust, neue Läufe | 7680/7680 | 0,261389 | 0,262775 | 0,262014 | 0,260745 | 41/7 |
| Verlust, 20 % fehlen | 3826/6073 | 0,258184 | 0,260112 | 0,259914 | 0,259243 | 32/16 |
| Verlust auf 25 % | 7680/7680 | 0,224213 | 0,229436 | 0,229689 | 0,228785 | 24/24 |
| Signal kehrt zurück | 7680/7680 | 0,124255 | 0,122473 | 0,122700 | 0,122812 | 4/44 |

¹ Nach jedem Lauf haben wir die gesamte Anpassung gleichmäßig auf die gewerteten Begegnungen verteilt. Dieser Vergleich nutzt zukünftige Informationen und dient nur zur Prüfung des Zeitpunkts.

**Ergebnis.** Nach Signalverlust sank der Fehler gegenüber dem Umkehrmodell in 41 von 48 neuen Läufen. Die Häufigkeitsschätzung und die gleichmäßige Verteilung schnitten im Mittel noch besser ab. Bei stabilem Signal stieg der Fehler in allen 48 Läufen. Weniger Vertrauen kann helfen. Ob der Beobachter den richtigen Zeitpunkt erkennt, bleibt offen.

**Modellannahmen.** Für einen positiven langfristigen Mittelwert *b*, einen kurzfristigen Mittelwert *r* und den Abstand *g* in Wortvorkommen beträgt der Anteil der Verschiebung in Richtung 50 % genau *2^(−g/4) × 4b × clamp(8 × (b/2 − r), 0, 1)*. Zeitskalen und Verstärkung stammen aus Vorversuchen. Die Werte eines simulierten Detektors erlauben keine Aussage über Sprachverständnis, Gefühle oder biologische Gleichwertigkeit.

## Wenn sich ein Muster umkehrt

Ein bekanntes Wort steht neben einem neuen. Zweimal blieb der Bilddetektor stumm. Beim letzten Mal folgte darauf ein Treffer. Kann die Auswertung eine Umkehr in anderen Fällen nutzen, bevor sie das Ergebnis für diese Folge kennt?

[Alex übertrug einen relativen Größenvergleich auf neue Beispiele.](https://pubmed.ncbi.nlm.nih.gov/1935007/) In einer anderen Studie [wechselte bei Keas die Zuordnung zu unterschiedlichen Zeitpunkten](https://link.springer.com/article/10.1007/s10071-021-01524-1). Daraus übernahmen wir Fragen zur Übertragung und zum Wechsel. Die [Simulation](tests/SightPolarityChecks.cs) sagt die Antwort eines Bilddetektors voraus. Daraus lässt sich kein Wortverständnis eines Graupapageis ableiten.

**Der Vergleich.** Zwei frühere Ergebnisse ergeben vier mögliche Folgen. Es gibt 16 Möglichkeiten, jeder Folge eine Ja- oder Nein-Prognose zuzuordnen. Die [neue Auswertung](src/SightPolarity.cs) führt jede Zuordnung doppelt. Eine Kopie kann Gewicht direkt an die vollständig umgekehrte Zuordnung abgeben. Bei der anderen bleibt es bei der bisherigen Zuordnung. Ein Muster kann auch an Gewicht verlieren, ohne dass sein Gegenteil gewinnt. Gleiche Chancen, zwölf feste Häufigkeiten und die [bisherige Vorhersage](#was-die-reihenfolge-verrät) konkurrieren ebenfalls um Gewicht.

Der Wechsel wird dem Modell nicht mitgeteilt. Jede Prognose steht vor dem Bildergebnis fest. Die Zeit zählt in Begegnungen mit dem bekannten Wort. Zusätzliche Kamerabilder erhöhen die Zahl der Beobachtungen nicht. Fehlende Ergebnisse unterbrechen die Folge. Bei alten Speicherständen beginnt der Vergleich ohne nachträgliche Wertung. Das [Beobachtungsfenster](src/CareReading.cs) zeigt die Fehler getrennt an. Die Prognosen bestimmen weder Äußerungen noch Handlungen.

**Neue Begleitwörter.** Jede Zeile umfasst 48 Durchläufe mit zwei bekannten Wörtern an beiden Positionen. Das Begleitwort war jedes Mal neu. Die Zufallsfolgen unterschieden sich von denen der Entwicklung. Gewertet wurden die Begegnungen 161–320 bei laufendem Lernen. Ausgangspunkt war meist das Gegenteil des älteren Ergebnisses mit 5 % Fehlern. Unregelmäßige Wechsel folgten nach 16–64 Begegnungen. Die Kontrollen behalten das übertragbare Gewicht bei oder verteilen es auf die 15 übrigen Zuordnungen. Kleinere mittlere quadratische Fehler sind besser. Die letzte Spalte vergleicht die Umkehr mit der bisherigen Vorhersage je Durchlauf.

| Muster | Nutzbar / eindeutig | Bisher | Bleiben | Umverteilen | Umkehren | Kleiner / größer |
|---|---:|---:|---:|---:|---:|---:|
| Stabil | 7680/7680 | 0,070078 | 0,057684 | 0,059298 | 0,059244 | 48/0 |
| Eine Umkehr | 7680/7680 | 0,114178 | 0,119825 | 0,111580 | 0,106903 | 48/0 |
| Umkehr alle 40 | 7680/7680 | 0,223429 | 0,224473 | 0,219533 | 0,182023 | 48/0 |
| Unregelmäßige Umkehr | 7680/7680 | 0,215487 | 0,217235 | 0,212484 | 0,181123 | 48/0 |
| Alle 16 Startregeln, unregelmäßige Umkehr | 7680/7680 | 0,201045 | 0,200633 | 0,199119 | 0,181010 | 48/0 |
| Jeweils neu ausgeloste Regel | 7680/7680 | 0,163032 | 0,164519 | 0,157304 | 0,162680 | 25/23 |
| Ab 161 zufällig | 7680/7680 | 0,262841 | 0,264359 | 0,264353 | 0,264230 | 3/45 |
| Unabhängig 25 % | 7680/7680 | 0,200198 | 0,199793 | 0,199801 | 0,199807 | 38/10 |
| Unabhängig 50 % | 7680/7680 | 0,256188 | 0,254539 | 0,254527 | 0,254518 | 46/2 |
| Alle 40, 20 % fehlen | 3864/6097 | 0,233639 | 0,235143 | 0,234539 | 0,226357 | 40/8 |
| Alle 40, 50 % fehlen | 968/3822 | 0,246744 | 0,247136 | 0,247014 | 0,246751 | 23/25 |

**Was ließ sich übertragen?** Wir betrachteten Folgen aus der vorherigen Phase, die erstmals wiederkehrten, nachdem bei demselben Wort an derselben Position bereits eine andere Folge beobachtet worden war. Bei 791 solchen Wiederholungen nach unregelmäßigen Umkehrungen sank der Fehler von 0,300634 auf 0,252282. Bei neu ausgelosten Regeln stieg er in 688 Fällen von 0,272648 auf 0,273804. Als die Vorhersagbarkeit ganz verschwand, schnitt die neue Schätzung in 45 von 48 Durchläufen schlechter ab. Bei 50 % fehlenden Ergebnissen waren nur 968 von 3.822 eindeutigen Beobachtungen nutzbar.

**Annahmen.** Anfangs entfällt die Hälfte des Gewichts auf die bisherige Prognose, ein Viertel auf konstante Raten und jeweils ein Achtel auf gleiche Chancen und die 32 Kopien. Jede Zuordnung gibt der erwarteten Antwort eine Wahrscheinlichkeit von 15/16. Für die Umkehr allein gilt eine Halbwertszeit von 16 Begegnungen für die Differenz der entgegengesetzten Gewichte. Der Übergang zu gleichen Chancen hat eine Halbwertszeit von 64, die Rückkehr zur Ausgangsverteilung von 256 Begegnungen. Das neue Ergebnis erhält den Anteil *n / (16 + n)*. Dabei zählt *n* nutzbare Beobachtungen mit einer Halbwertszeit von 256 Begegnungen. Die Werte stammen aus Vorversuchen.

## Was die Pause verrät

Ein simulierter Ton kam immer eine halbe Sekunde nach der letzten Körpermessung. Bei einem Gesicht betrug die Pause immer zwei Sekunden. Stress und Müdigkeit veränderten sich nach dem Ton gleichsinnig, nach dem Gesicht gegenläufig. Der Reiz sagte jedes Ergebnis richtig voraus. Die Pause allein schaffte das auch.

Die [Auswertung](src/BodyOrder.cs) vergleicht beide Vorhersagen für alle 21 Paare von Körpersignalen. Sie misst die Pause bis zum Reizbeginn, hält beide Schätzungen mit gleichem Beobachtungsgewicht fest und bewertet sie am selben späteren Ergebnis. Erst dann lernt sie daraus. Das [Beobachtungsfenster](src/CareReading.cs) nennt die häufigere Richtung nur, wenn der Reiz sowohl längerfristig als auch zuletzt besser abschnitt. Die separate Angabe zur Stärke der Änderungen bleibt sichtbar. Bei älteren Schätzungen ohne Sitzungsverlauf bleibt die Reihenfolge als unbekannt gekennzeichnet.

| Zweite Hälfte der [Simulation](tests/BodyIntervalChecks.cs) | Richtig / angezeigt ohne Zeitvergleich | Richtig / angezeigt mit Zeitvergleich |
|---|---:|---:|
| Reiz und Pause bleiben gekoppelt | 1.920 / 1.920 | Keine Anzeige |
| Pausen gemischt, Reiz bleibt aussagekräftig | 1.920 / 1.920 | 1.803 / 1.803 |
| Reize gemischt, Pause bleibt aussagekräftig | 50 / 103 | Keine Anzeige |
| Beide unabhängig vom Ergebnis | 59 / 115 | 6 / 9 |
| Zusammenhang mit dem Reiz kehrt sich bei unabhängigen Pausen um | 1.176 / 1.227 | 1.171 / 1.195 |

Pro Zeile gab es zwölf Durchläufe mit je 160 anfänglichen und 160 weiteren Episoden. Das Lernen lief bei der Auswertung weiter. Nach der Umkehr sank die Fehlerzahl von 51 auf 24. Auch fünf richtige Anzeigen entfielen. Zufallstreffer bleiben möglich. Wiederholte Pausen werden auf Millisekunden gerundet. Bei neuen Pausen zählen benachbarte Werte mit acht Schritten pro Verdopplung. Der kurzfristige Vergleich halbiert das Gewicht älterer Beiträge bei jeder Wertung. Diese technischen Annahmen gelten für die laufende Sitzung. Der Vergleich wirkt sich auf keine Handlungswahl aus.

Alex übertrug relative Größenvergleiche auf unbekannte Beispiele. [Pepperberg, 1991](https://pubmed.ncbi.nlm.nih.gov/1935007/). Diese Frage der Übertragbarkeit motivierte das Mischen. In einem anderen Versuch mit Tauben verringerte sich der Einfluss der Zeit bei zusätzlichen aussagekräftigen Reizen. [McMillan & Roberts, 2013](https://pubmed.ncbi.nlm.nih.gov/23627800/). Wie ein Graupapagei solche simulierten Körperveränderungen erlebt, bleibt offen.

## Warum die Füße nach der Landung verrutschten

Im Sinkflug streifte eine Feder den Kopf des Nachbarn. Der spätere Versatz hatte eine andere Ursache. Beim Vorbeugen zum Wasser erreichte der Schwanz den rechten Rand des inzwischen ruhenden Rumpfs. Ohne Biegung nach der Landung betrug die erste Überlappung in sechs Durchläufen nur 0,16–0,68 px. In der [vorigen Version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/835d1d6a33923c556a8885a91ffcfe7b0fe4a67a) konnten die Schäfte im Flug nachgeben. Sobald die Zehen Halt hatten, konnten sie sich nur noch entspannen. Beim nächsten Kontakt verschob sich der ganze Vogel.

Bei einem kürzlich erfassten Griff und vermessenen Körperteilen des Nachbarn prüft die [Platzierung](src/RoomTravel.cs) jetzt, ob die [Schwanzfedern](src/TailFeathers.cs) weit genug nachgeben können. Sie prüft den Weg vor und nach dem Runden auf Bildschirmpixel. Ein grober Flügelumriss allein löst keine Biegung aus. Reicht der Platz weiterhin nicht aus, kann sich der Griff verschieben.

| Nachbar im Sinkflug des Modells | Früherer Fußversatz nach 471 ms bei 24 / 30 / 60 Hz | Jetzt bis 941 ms |
|---|---:|---:|
| 1 px nach links | 1 / 1 / 1 px | 0 / 0 / 0 px |
| 3 px nach links | 3 / 4 / 3 px | 0 / 0 / 0 px |

[Sechs simulierte Landungen](tests/FlightRecoveryChecks.cs) auf einem festen Ast. Null bedeutet, dass der Bezugspunkt der Füße bei jeder Messung höchstens 0,000001 px vom Landepunkt abwich. Beim erneuten Zeichnen unter Last blieben die Federflächen gleich. Wir messen nur die Position. Die laufende Sitzung und die Entscheidungen blieben unverändert.

[Dickinson und Kollegen](https://pmc.ncbi.nlm.nih.gov/articles/PMC10170200/) verglichen Schwanzfederschäfte verschiedener Vogelarten im Dreipunktbiegeversuch. Das hilft, die Verformung der Federn von der Bewegung des Körpers zu unterscheiden. Der gemeinsame Spielraum von 12°, die Grenze von 180°/s und die Relaxationszeit von 70 ms sind Modellannahmen. Für diesen Kontakt fehlt uns eine Kalibrierung am Graupapagei.

## Wenn der Nachbar im Sinkflug die Position wechselt

Die [sechs Rechtecke des anderen Vogels](tests/FlightRecoveryChecks.cs) rückten im Sinkflug um einen Pixel nach links. Bei 30 Hz drehte sich eine Feder zur Kopfkante hin, während sich der Rumpf schon entfernte. Die bisherige Kollisionsberechnung hob den ganzen Vogel an. Bei drei Pixeln Versatz nach links trat bei 24 Hz ein stärkerer Rücksprung auf.

Wir verglichen beide Verschiebungen bei 24, 30 und 60 Hz mit der [bisherigen](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/0ba13b7c8c7a02d0830c18ccbd41d1903957a6b6) und der [neuen Berechnung](src/TailTangent.cs). Ab 1,90 s bewegen sich alle sechs Bereiche über 240 ms gemeinsam in ganzen Pixeln. Der Ast bleibt fest. Zwischen 1,90 und 2,42 s maßen wir, wie weit die Rumpfmitte den vorigen vertikalen Schritt zurücklief. Die letzte Spalte zeigt die größte zweidimensionale Abweichung von der Geraden zwischen den beiden Nachbarbildern.

| Versatz nach links | Bildrate | Vertikaler Rücksprung in px | Abweichung in px |
|---|---:|---:|---:|
| 1 px | 30 Hz | 3,80 → 0 | 6,46 → 4,72 |
| 3 px | 24 Hz | 10,21 → 0 | 10,76 → 3,04 |

In den vier übrigen Läufen gab es bei beiden Verfahren keinen vertikalen Rücksprung. Der Federstreifen muss vor und nach der Drehung dieselbe freie Kante überragen. Die [Berechnung](src/RoomTravel.cs) lässt den Rumpf nur weiter nach außen gleiten, wenn der ganze Körper auf beiden Teilstrecken vor und nach der Pixelrundung frei bleibt. Den Versatz begrenzen Streifenbreite und ursprüngliche Höhenkorrektur. Geht die Abwärtsbewegung weiter, kann eine nähere freie Position einen zu großen seitlichen Schritt verkürzen. [Geometrieprüfungen](tests/FlightBendChecks.cs) begrenzen den Weg in beiden Projektionen.

**Wie ging es nach der Landung weiter?** In allen sechs Läufen blieb der Fußbezugspunkt in den ersten acht Bildern mit Halt am Ast stehen. Bei 60 Hz sind das nur 133 ms. Deshalb beobachteten wir jeden Lauf bis 471 ms nach Flugende. Die erste spätere Verschiebung trat nach 400–467 ms auf. Die Berechnung führte sie jeweils auf eine Überlappung mit dem projizierten Körper des anderen Vogels zurück, der inzwischen stillstand.

| Anderer Körper | Verschiebung des Fußbezugspunkts nach rechts bei 24 / 30 / 60 Hz |
|---|---:|
| 1 px nach links | 1 / 1 / 1 px |
| 3 px nach links | 3 / 4 / 3 px |

Bei 30 Hz betrug der Versatz einen Pixel mehr. Die [längere Beobachtung](research.de.md#warum-die-füße-nach-der-landung-verrutschten) verfolgt den Schwanz beim Vorbeugen. Wir prüfen die gemeldeten Positionen. Der Weg des anderen Körpers dazwischen bleibt unbekannt. [Versuche mit *Forpus coelestis*](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) erfassten Kräfte an Messstangen. Aus den simulierten Koordinaten lassen sich weder Zehenkräfte noch die Qualität des Griffs eines Graupapageis ableiten. Die laufende Sitzung und die Entscheidungen blieben unverändert.

## Was die Reihenfolge verrät

Ein vertrautes Wort bekommt jedes Mal ein anderes Nachbarwort. Der Detektor schlägt in einem Viertel der Fälle an. Hilft die Reihenfolge der beiden letzten Ergebnisse bei der nächsten Vorhersage? [Alex übertrug einen Größenvergleich auf neue Beispiele.](https://pubmed.ncbi.nlm.nih.gov/1935007/) Diese Frage zur Übertragung aus *The Alex Studies* gab den Anstoß zum Wechsel des Nachbarworts. Wir schätzen die Wahrscheinlichkeit eines Detektortreffers. Wortverständnis lässt sich daraus nicht ableiten.

Der [Vergleich](src/SightPatterns.cs) gibt der bisherigen Vorhersage aus der Reihenfolge anfangs das halbe Gewicht. Den Rest teilen sich zwölf feste Trefferquoten von 1/24, 3/24, …, 23/24 zu gleichen Teilen. Alle Vorhersagen stehen vor dem Ergebnis fest. Jedes in zeitlicher Folge eintreffende Ergebnis multipliziert die Gewichte mit der jeweils zugewiesenen Wahrscheinlichkeit. Danach normieren wir sie. Nach 256 Hörereignissen desselben Wortes halbieren sich der Abstand zu den Anfangsgewichten und der Beitrag früherer Beobachtungen. Die gewichtete Zahl verwertbarer Beobachtungen mal dem Gesamtgewicht der festen Quoten ergibt *s*. Die bisherige Vorhersage rückt um den Anteil *s / (16 + s)* zum gewichteten Mittel. Die Zahlen sind Modellannahmen aus Vorversuchen.

Der [Test](tests/SightPatternChecks.cs) mischt zwei Wörter an zwei Positionen. Jede Zeile umfasst 64 Läufe mit neuen Startwerten. Bei den 16 Regeln sind es je 16 Läufe mit 11 % Rauschen. Das Lernen läuft durchgehend. Wir vergleichen die mittleren quadratischen Fehler der Begegnungen 161–320. Kleinere Werte sind besser. Die Umkehr beginnt bei Begegnung 161. „Wechsel“ bedeutet, dass das Ergebnis von dem zwei Beobachtungen zuvor in derselben Reihe abweicht. Ein fehlendes Ergebnis unterbricht die Folge. Die letzte Spalte zählt die Läufe mit kleinerem oder größerem Fehler.

| Erkennung | Verwertbar / klar | Reihenfolge | Mit Quoten | Kleiner / größer |
|---|---:|---:|---:|---:|
| 5 % | 10240/10240 | 0,052299 | 0,050972 | 63/1 |
| 95 % | 10240/10240 | 0,052251 | 0,050823 | 64/0 |
| 25 % | 10240/10240 | 0,195154 | 0,192350 | 63/1 |
| 50 % | 10240/10240 | 0,253993 | 0,254122 | 25/39 |
| 5 % → 50 % | 10240/10240 | 0,277491 | 0,278803 | 3/61 |
| 95 % → 50 % | 10240/10240 | 0,275329 | 0,276479 | 4/60 |
| 5 % → 95 % | 10240/10240 | 0,108825 | 0,105975 | 60/4 |
| 81 % → 17 % | 10240/10240 | 0,192038 | 0,190836 | 49/15 |
| Wechsel 95 % | 10240/10240 | 0,070419 | 0,070473 | 0/64 |
| Wechsel 95 % → 5 % | 10240/10240 | 0,112297 | 0,112237 | 27/37 |
| Wechsel 95 % → 50 % | 10240/10240 | 0,260458 | 0,260595 | 7/57 |
| Umkehr alle 40 Begegnungen | 10240/10240 | 0,221665 | 0,222453 | 2/62 |
| Umkehr, 20 % fehlen | 5326/8240 | 0,139826 | 0,140068 | 16/48 |
| Umkehr, 50 % fehlen | 1301/5105 | 0,173623 | 0,175292 | 10/54 |
| 16 Regeln | 40960/40960 | 0,125502 | 0,125495 | 61/195 |
| 25 %, 20 % fehlen | 5326/8240 | 0,195506 | 0,193433 | 54/10 |
| 25 %, 50 % fehlen | 1301/5105 | 0,193714 | 0,192762 | 38/26 |

Bei einer festen Trefferquote von 25 % sank der Fehler in 63 von 64 Läufen. Als die Hälfte der Ergebnisse verdeckt war, hatten nur 1.301 von 5.105 klaren Beobachtungen zwei nutzbare Vorgänger. Über alle klaren Beobachtungen einschließlich der identischen Ersatzwerte sank der Fehler bei dieser festen Quote von 0,195433 auf 0,195190. Bei denselben Lücken und einer Umkehr der Folge stieg er von 0,198330 auf 0,198756. Die [Anzeige](src/CareReading.cs) führt beide Werte getrennt. Keiner beeinflusst die Wahl einer Handlung.

[Ältere Speicherstände](tests/SightTripleChecks.cs) behalten das bisherige Modell. Die neue Auswertung beginnt ohne eigene Beobachtungen. Pro Wort, Position und Detektor speichert sie 13 Gewichte und eine gewichtete Anzahl. Verspätete Ergebnisse zählen für den Vorhersagefehler, verändern aber diesen neueren Zustand nicht.

## Wenn zwei frühere Veränderungen die nächste erklären

In einer simulierten Folge machte die Anzeige 1.440 richtige Aussagen über Stress und Müdigkeit. Eine Vorhersage ohne den aktuellen Sinnesreiz war genauso genau. Beide hatten eine Reihenfolge gelernt.

**A** bedeutet, dass sich beide Werte in dieselbe Richtung ändern. Bei **B** bleibt mindestens ein Wert gleich, bei **C** ändern sie sich gegenläufig. In der wiederholten Folge A B C A C B kann auf A sowohl B als auch C folgen. Auf C und dann A folgt immer C. Jede Folge gleicher Zeichen hat die Länge eins.

Das [Sitzungsgedächtnis](src/BodyOrder.cs) vergleicht den Sinnesreiz für jedes von 21 Wertepaaren mit den neun möglichen Kombinationen der beiden vorherigen Zeichen. Beide Schätzungen beruhen auf denselben zulässigen Episoden. Bei jeder Aktualisierung verliert die betreffende Zeile 5 % ihres Gewichts. Vor der Zugabe einer halben Stimme je Ergebnis erhalten beide Zeilen dasselbe Gewicht. Bei einem neuen Übergang zählt für den Vergleich nur das letzte Zeichen. Die [Anzeige](src/CareReading.cs) hält dann die Häufigkeitsaussage zurück. Lücken unterbrechen die Folge. Die Bewertung erfolgt vor dem Lernen. Stimmung, Bewegung und Entscheidungen bleiben unberührt.

**[Geänderte Reihenfolge](tests/BodyTransitionChecks.cs).** Pro Zeile gab es zwölf künstliche Durchläufe. Nach 180 Episoden werteten wir jeweils weitere 180 bei fortgesetztem Lernen aus. Angegeben sind richtige Aussagen im Verhältnis zu allen angezeigten Aussagen bei 2.160 Gelegenheiten. Ein Strich bedeutet, dass keine Aussage erschien. Die frühere Prüfung berücksichtigte bereits Ausgangslage, letzte Veränderung und Länge der Folge.

| Spätere Episoden | Frühere Prüfung | Mit zwei Veränderungen |
|---|---:|---:|
| Folge fortsetzen | 1.440 / 1.440 | — |
| Reize mischen, Zusammenhang beibehalten | 1.440 / 1.440 | 1.335 / 1.335 |
| Reize mischen, Körperfolge beibehalten | 44 / 145 | — |
| Reize mischen und A mit C vertauschen | 918 / 983 | 876 / 876 |
| Reize und Ergebnisse getrennt mischen | 53 / 166 | 1 / 4 |

Bei erhaltenem Zusammenhang entfielen 105 richtige Aussagen. Beim getrennten Mischen blieben drei Fehler. In einem weiteren Versuch stimmten die Schätzungen bei 4 Hz mit denen bei 40 Hz und vier Ablesungen pro Bild überein. Simulierte Messwerte belegen weder Ursachen noch Gefühle.

Aus *The Alex Studies* stammt die Frage, was bei veränderter Darbietung erhalten bleibt. [Alex verglich Größen](https://pubmed.ncbi.nlm.nih.gov/1935007/) an neuen Beispielen. [Bei vier Tauben](https://pubmed.ncbi.nlm.nih.gov/36650396/) wurden Zeit und Rückmeldung in einer Farbfolge untersucht. Die neun Kombinationen und die Gewichtung sind Modellannahmen.

## Die Breite des Schwanzes

Beim [vorigen Überflug](#wenn-eine-gerade-die-ecke-schneidet) verlangte das Rechteck um den Schwanzfächer noch einen seitlichen Schritt, obwohl die Federn schon am Kopf vorbei waren. Bei 24 Hz mit dem kurzen Intervall zuerst betrug die alte Korrektur 21,5 Pixel. Angezeigt wurden 22. Die [kleinste ganzzahlige Verschiebung](src/TailTangent.cs), bei der alle gemessenen Federstreifen frei waren, betrug 20 Pixel. Dort beginnt die Entlastung jetzt an der gezeichneten Position. Beide Teilwege müssen frei bleiben und zusammen vor und nach dem Runden in die ursprüngliche Weglänge passen.

| Takt, kurzes Intervall zuerst | Seitlicher Rückweg (px) | Sprung nach oben (px) | Abweichung über beide Achsen (px) |
|---|---:|---:|---:|
| 24 Hz | 1,12 → 0,13 | 0 → 0 | 4,78 → 3,52 |
| 30 Hz | 0,81 → 0,38 | 0,87 → 0 | 5,64 → 4,04 |

Die [Landeprüfung](tests/FlightRecoveryChecks.cs) umfasst zwölf feste Frequenzen sowie sechs Frequenzen mit Intervallen von 80 % und 120 % in beiden Reihenfolgen. Bei allen 24 Überflügen blieb der Fußreferenzpunkt nach der Landung acht Messungen lang stabil. Frühere Einträge schrieben die 24 Messungen aus drei Landungen irrtümlich jeder einzelnen Landung zu. Die [Messwerte](tests/FlightBendChecks.cs) gelten für 1,90 bis 2,42 s. Bei konstanten 17 Hz bleiben seitlich 2,38 Pixel Rückweg. In einem getrennten Lauf bestanden zwölf weitere Frequenzen in beiden Reihenfolgen dieselben Prüfungen. Ein bewegtes Gegenüber ist eine eigene Frage.

## Wenn eine Gerade die Ecke schneidet

Bei 24 Hz sank der Rumpf zunächst um 11,30 Pixel und sprang dann um 9,21 Pixel nach oben. Im geänderten [Überflug](tests/FlightRecoveryChecks.cs) sank er um 11,30 und anschließend um 3,79 Pixel. Der Kopf unter dem Schwanz blieb in beiden Durchläufen unbewegt. Das Flugziel blieb gleich.

Eine Gerade zwischen zwei freien Positionen kann die Ecke schneiden. Hat die [Kontaktberechnung](src/RoomTravel.cs) bereits ein Gleiten nach außen gefunden, kehrt dabei aber die Sinkbewegung um, prüfen wir einen [zweiten Weg](src/TailTangent.cs). Alle projizierten Körperteile müssen sich zuerst auf alter Höhe seitlich und dann an der neuen Position senkrecht bewegen können. Nur die Federstreifen dürfen eine blockierte Diagonale ersetzen. Für die anderen Körperteile muss auch die Diagonale frei sein. Beide Abschnitte zusammen dürfen den Weg der Rumpfmitte gegenüber dem ursprünglichen korrigierten Schritt weder vor noch nach der Rundung verlängern. Das ist eine geometrische Prüfung zwischen zwei Messungen. Es wird kein Zwischenbild gezeichnet.

Der [Vergleich](tests/FlightBendChecks.cs) erfasst den Zeitraum von 1,90 bis 2,42 s im gleichen simulierten Überflug bei zwölf festen Frequenzen. Bei 24 Hz sank die größte Abweichung über beide Achsen von 10,51 auf 4,41 Pixel. Der seitliche Rückweg blieb bei 0,98 Pixeln. Über alle zwölf Frequenzen erreichte der vertikale Rückweg in diesem Abschnitt höchstens 0,022 Pixel. Alle zwölf Landungen hielten für acht weitere Posen. Über eine konkrete Begegnung im laufenden Programm lässt sich daraus nichts ableiten.

**Ungleiche Abstände im Stand [9b79abf](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/9b79abf8aa00bb900a5629a3418496ea454384bd).** Im Prüfprogramm zuerst `ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail,new[]{24,40,60},-.2)` und getrennt davon dieselbe Prüfung mit `new[]{30,50,68}` ausführen. Beim kurzen Intervall zuerst ergaben sich bei nominell 24 Hz seitlich 1,12 Pixel Rückweg und 4,78 Pixel Abweichung über beide Achsen. Bei nominell 30 Hz betrug der vertikale Rückweg 0,87 Pixel. Beide Reihen brachen beim ersten Fehler ab. In umgekehrter Reihenfolge mit `+.2` bestanden alle sechs Prüfungen. Die Grenzen gelten für diesen Aufbau.

## Eine Feder gleitet um die Ecke

Bei 17 Hz sank der Rumpf weiter, während der Schwanz den unbewegten Kopf passierte. Im [früheren Durchlauf](#ein-übersehener-ruck-vor-der-landung) war der Rumpf hier um 12,44 Pixel nach oben gesprungen. Dafür wuchs im selben Abschnitt der größte seitliche Rückweg von 1,64 auf 2,38 Pixel. Wir prüfen jetzt beide Achsen zusammen.

| Aktualisierungen pro Sekunde | Vertikaler Rückweg vorher → nachher (px) | Räumliche Abweichung im Bild vorher → nachher (px) |
|---|---:|---:|
| 17 | 12,44 → 0,00 | 15,63 → 7,22 |
| 24 | 10,21 → 9,21 | 10,84 → 10,51 |
| 30 | 3,81 → 1,81 | 6,48 → 5,60 |

Die [Prüfung beider Achsen](tests/FlightBendChecks.cs) erfasst die Rumpfmitte mit gerundetem Bildversatz zwischen 1,90 und 2,42 s desselben simulierten Flugs. Der Rückweg misst, wie viel Strecke der nächste Schritt wieder zurücknimmt. Die Abweichung ist der Abstand zum Mittelpunkt der beiden benachbarten Positionen. Jede Spalte enthält ihr eigenes Maximum. Über den **gesamten Flug** betrug der größte vertikale Rückweg bei 17 Hz noch 1,88 Pixel.

Gleitet eine Feder bereits nach außen, sucht die [Geometrieberechnung](src/TailTangent.cs) eine Gerade durch die Ecke. Auf deren freier Seite muss der Schwanz zu Beginn und am Ende des Intervalls liegen. Wir prüfen die genaue und die gerundete Lage getrennt. Die kleinere Korrektur darf den Rumpfschritt nicht verlängern. Außerdem wird die ganze Bewegung erneut gegen alle festen Flächen geprüft. Beim [Abbau der Verschiebung](src/RoomTravel.cs) zählt nun auch der Weg, um den die freie Flugbahn dem aufgehaltenen Körper vorausgeeilt ist. Dieser Anteil fehlte nach einer leichten Berührung im schnellen Sinkflug.

Die [Landeprüfung](tests/FlightRecoveryChecks.cs) umfasst jetzt neun Frequenzen von 17 bis 144 Hz. In allen neun Fällen blieben die Landung und weitere acht gestützte Posen erhalten. Das Spitzentempo des Fußreferenzpunkts sank bei 68 Hz von 509,88 auf 432,64 px/s, bei 90 Hz von 513,67 auf 438,57 und bei 144 Hz von 537,55 auf 486,41. Die Grenze von 500 px/s gilt für diese Anordnung. In diesem Stand blieb der Ruck bei 24 Hz bestehen. Die Änderung betrifft die Kontaktmechanik. Wir haben keinen Flug vorgegeben und die laufende Sitzung unberührt gelassen.

## Ein übersehener Ruck vor der Landung

Die Füße erreichten den Ast und hielten ihn für weitere acht Posen. Wenige Bilder zuvor war der Rumpf um 12,44 Pixel gestiegen und gleich danach um 18,76 Pixel gefallen. Beides geschah im **selben isolierten Überflug** bei 17 Hz. Im [Versuchsaufbau](tests/FlightRecoveryChecks.cs) streift der Schwanz den Kopf eines unbewegten Gegenübers aus sechs Körperflächen. Der sichere Halt und ein Spitzentempo unter 500 px/s hatten den Ruck verdeckt.

Die [neue Messung](src/FlightBend.cs) verfolgt die Mitte des projizierten Rumpfrechtecks auch bei einer Blockade oder auf dem Rückweg. Für drei aufeinanderfolgende Messungen vergleichen wir die mittlere Höhe mit der zeitlich passenden Höhe auf der Geraden zwischen den äußeren Punkten. Positive Werte weisen nach unten. Zusätzlich messen wir, wie viel Weg der nächste Schritt wieder zurücknimmt. Eine beschleunigte Abwärtsbewegung kann stark von der Geraden abweichen und trotzdem ihre Richtung beibehalten.

Nach 2,118 s hatte sich der Fußreferenzpunkt auf der freien Bahn um 14,89 Pixel nach unten bewegt. Die [Kontaktberechnung](src/RoomTravel.cs) versetzte ihn in diesem einzelnen Bild um 27,39 Pixel nach oben. Im nächsten Bild blieben davon noch 24,11 Pixel übrig.

| Takt | Schritte bei größter Abweichung (px) | Abweichung (px) | Nachwirkung des Kontakts und neue Korrektur zusammen (px) | Rückweg vor der Rundung (px) |
|---|---:|---:|---:|---:|
| 17 Hz | −12,44 und +18,76 | −15,60 | −15,34 | 12,10 |
| 30 Hz | +9,05 und −3,81 | +6,43 | +6,08 | 3,53 |
| 60 Hz | −5,78 und +1,41 | −3,60 | −3,14 | 0,98 |

Bei 17 Hz trug die freie Bahn +1,00 Pixel bei, die Haltung −0,63 und die Rundung −0,63. [Unabhängige Prüfungen](tests/FlightBendChecks.cs) trennen die Anteile in 4.374 Geometrien. Werteten wir nur jedes zweite Bild des Laufs bei 60 Hz aus, betrug die größte absolute Abweichung 8,31 Pixel. Eine Neuberechnung bei 30 Hz ergab 6,43 Pixel.

**Ausgangswert bei [fc9f83f](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/fc9f83f99df3505561a620d07476d0e7f3a52aba)**

Die Zusatzreihe lässt sich mit `ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail,new[]{34,120,68})` im Prüfprogramm wiederholen. Bei 68 Hz erreichte der Fußreferenzpunkt 509,88 px/s. Der bisherige Grenzwert für diese Geometrie liegt bei 500 px/s. Im Intervall bis 2,176 s gab es keine neue vertikale Korrektur. Zum Abwärtstempo trugen der freie Sinkflug 205,73 px/s und der Abbau des früheren Versatzes 304,02 px/s bei. Das sind die Differenzen aufeinanderfolgender Werte von `Path` und `Carry`, jeweils mit 68 multipliziert.

Die [Anzeige](src/CareReading.cs) zeigt den aktuellen oder den letzten Überflug. Die Messung greift nicht in die Steuerung ein. Eine [Studie an Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) erfasste Flugbahnen und Kräfte am Landeast. Aus den Pixeln des Modells lassen sich weder Griffkraft noch eine biologische Geschwindigkeitsgrenze für Graupapageien oder der Verlauf einer laufenden Sitzung ableiten.

## Gleiche Annäherung trotz Richtungswechsel

In 25 ms sank der Abstand von 6 auf 4 Pixel. Einmal bewegte sich der Bezugspunkt am Fuß geradeaus, einmal nach oben und einmal nach unten. Die [Annäherungsgeschwindigkeit und beide Beiträge](#welches-ende-des-abstands-bewegte-sich) waren jedes Mal gleich. Wie lassen sich diese Fälle unterscheiden?

Die [Beobachtung](src/FlightTiming.cs) nutzt die letzten zwei Meldungen außerhalb des Kreises mit einem Radius von 5 % der ursprünglichen Flugstrecke. Sie bestimmt die Geschwindigkeiten von Fußbezugspunkt und Landeplatz getrennt. Liegt die nächste Meldung im Kreis, vergleichen wir beide Positionen mit der Fortschreibung dieser Geschwindigkeiten über das tatsächliche Zeitintervall. Die Tabelle zeigt die gemessene Position abzüglich der Vorhersage in Bildschirmpixeln. Positive Werte weisen nach rechts und unten.

| [Konstruierter Anflug](tests/ApproachResidualChecks.cs) | Annäherung | Fuß horizontal | Fuß vertikal | Landeplatz, beide Achsen |
|---|---:|---:|---:|---:|
| Geradeaus | 80 px/s | 0 | 0 | 0 |
| Nach oben | 80 px/s | +0,80 | −2,40 | 0 |
| Nach unten | 80 px/s | +0,80 | +2,40 | 0 |

In 648 getrennten Geometrien änderten wir beide Geschwindigkeiten nach der Vorhersage unabhängig voneinander. Wir variierten die Richtung und beide Zeitintervalle. In 144 Fällen hoben sich gleich große Änderungen in derselben Richtung in der Relativposition auf. In weiteren 144 Fällen verdoppelten entgegengesetzte Änderungen die relative Abweichung. Fehlt eine frühere Außenmessung, liegt sie über 180 ms zurück oder folgt der Wiedereintritt unmittelbar auf den Austritt, bleibt nur die Messung mit zwei Punkten.

**Was kann die Rundung erklären?** Bei gleichmäßiger Bewegung können aus 91,5, 94,5 und 97,5 Pixeln die Werte 92, 94 und 98 werden. Aus dem ersten Schritt ergeben sich nun 96 als Vorhersage. Allein dadurch entstehen +2 Pixel Abweichung. Bei Rundung auf ganze Pixel und einem Verhältnis *r* von neuem zu altem Zeitintervall gehen die drei Fehler mit den Gewichten *r*, −(1 + *r*) und 1 ein. Die Grenze beträgt 1 + *r* Pixel je Achse und Punkt. Wir prüften 576 Kombinationen der Fehlergrenzen. Die Differenz zweier Punkte kann den Wert verdoppeln.

**[Simulierte Landungen](tests/RelativeApproachChecks.cs).** In allen 72 auswertbaren Anflügen ruhte der Landeplatz bereits. Der Fußbezugspunkt blieb horizontal um 0,473–0,634 Pixel hinter der Vorhersage zurück. Vertikal sahen wir beim Eintritt in diesen Fällen keine Abweichung. Ein Sprung in einer anderen Flugphase oder ein Fehler in der laufenden Anwendung bleibt möglich.

Die [Anzeige](src/CareReading.cs) nennt nach der Landung die Abweichungen und die mögliche Rundungsgrenze. [Bhagavatula und Biewener](https://pubmed.ncbi.nlm.nih.gov/40260591/) erfassten Bewegung und Kräfte bei Landungen von Rosenköpfchen auf einer schwingenden Stange. Aus unseren Bildschirmkoordinaten lassen sich Kontaktkraft, Krallengriff und Ursache einer Drehung nicht ableiten. Flugbahn, Zeitgedächtnis und Entscheidungen bleiben unberührt.

## Welches Ende des Abstands bewegte sich?

Die bisherige Zeitmessung bezog sich auf einen Kreis um den ursprünglichen Landepunkt. Verschiebt sich der Ast, kann der Kreis zurückbleiben. Die [neue Messung](src/FlightTiming.cs) erfasst zusätzlich das letzte Messpaar, bei dem der Bezugspunkt der Füße von außen in den Kreis um den aktualisierten Landepunkt gelangte. Beide Radien betragen 5 % der ursprünglichen Flugstrecke.

In [120 getrennten Beispielen](tests/RelativeApproachChecks.cs) schrumpfte der Abstand in 25 ms um 1,25 Pixel. Jede Zeile umfasst 24 Kombinationen aus Richtung, Maßstab und Zeitursprung. Positive Beiträge verkleinern den Abstand, negative vergrößern ihn.

| Projizierter Fußbezugspunkt (px/s) | Landepunkt (px/s) | Mittlere Annäherung (px/s) |
|---:|---:|---:|
| −10 | +60 | 50 |
| 0 | +50 | 50 |
| +30 | +20 | 50 |
| +70 | −20 | 50 |
| +110 | −60 | 50 |

Bei einer Kurve addieren wir die beiden Vektoren vom Bezugspunkt der Füße zum Landepunkt und teilen durch die Summe ihrer Längen. Wir bilden das Skalarprodukt dieses Vektors mit der Verschiebung der Füße und mit der negativen Verschiebung des Landepunkts. Nach Division durch die Zeit ergibt die Summe beider Beiträge die gemessene Abstandsabnahme pro Sekunde. Der Verlauf zwischen den Bildern und der Zeitpunkt des Zehenkontakts bleiben offen.

**Ein anderes Messintervall.** Bei [120 simulierten Anflügen](tests/ReturnedRailChecks.cs) ließen sich 72 kleine Verschiebungen vergleichen. In zwei spiegelbildlichen Fällen ergab die alte Messung 1,59715 s. Relativ zum aktualisierten Punkt lag der Eintritt zwischen 1,600 und 1,625 s. In diesem Intervall stand der Landepunkt bereits still. In zwölf separaten diagonalen Beispielen führte ein weit entfernter Bildschirmursprung zu Rundungsfehlern an der Grenze von 1,5 px. Die Messung bleibt nun erhalten. Alle 48 tatsächlichen Überschreitungen auf 1,5000015 px wurden weiterhin verworfen.

Die [Anzeige](src/CareReading.cs) zeigt nach bestätigter Landung das Intervall und beide Beiträge. Bei einer Messlücke über 180 ms während des Eintritts oder der Bestätigung entfällt die zusätzliche Anzeige. Die Werte beeinflussen weder die Flugsteuerung noch das Zeitgedächtnis. [Bhagavatula und Biewener](https://pubmed.ncbi.nlm.nih.gov/40260591/) untersuchten Rosenköpfchen bei der Landung auf einer schwingenden Stange. Die Pixelgrenzen und simulierten Geschwindigkeiten sind für Graupapageien nicht kalibriert.

## Warum bei der Landung jeder zweite Kontakt ausfiel

Ein schmaler Streifen der Kontur des anderen Vogels passte in die Lücke zwischen Schädel und Schnabel. Beim ersten Fußkontakt verwarf die [Kollisionsberechnung](src/RoomTravel.cs) die getrennten Umrisse. Das gemeinsame Rechteck füllte die Lücke, schob den Körper zur Seite und unterbrach den Kontakt. Dadurch galten wieder die einzelnen Umrisse. Dieser Wechsel wiederholte sich, obwohl beide Posen stillstanden.

Wir wiederholten dieselbe [simulierte Landung](tests/LandingHeadChecks.cs) von beiden Seiten mit 19, 40 und 80 Hz. Pro Durchlauf werteten wir die acht Bilder nach dem ersten Kontakt aus. Eine unabhängige [Zeitmessung](src/FlightTiming.cs) erhielt die Positionen und Kontaktmeldungen mit einem Lerngewicht von eins. Sie konnte den Flug nicht beeinflussen.

| Messgröße | [Vorher](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/73450eae0bb1be43672da57d431fc77bc70cb829) | Mit durchgehender Kopfmessung |
|---|---:|---:|
| Bilder ohne Kontakt je Durchlauf | 4 von 8 | 0 von 8 |
| Größter seitlicher Versatz | 4,64 px | 0 px |
| Durchläufe mit einem bestätigten Landeintervall | 0 von 6 | 6 von 6 |

Die Berechnung verwendet die passenden Flächen von Kopf, Ober- und Unterschnabel bis zum letzten Flugbild. Bei kleinen Griffkorrekturen muss der gesamte Weg sowohl vor als auch nach der Rundung auf Bildschirmpixel frei sein. In allen 18 Fällen mit einer echten Unterbrechung durch eine Fläche verwarf das [Zeitgedächtnis](src/TouchdownTiming.cs) das feine Intervall. Bei fehlenden oder widersprüchlichen Messungen greift wieder die gröbere Begrenzung. Ziel, Absicht, Aktion und Zufallsstartwert blieben gleich. Der Versuch erklärt eine Ursache für seitliches Zittern in der Simulation.

**Biologischer Vergleich.** [Roderick und Kollegen](https://elifesciences.org/articles/46415) filmten Blaugenick-Sperlingspapageien und maßen die Kräfte an der Sitzstange. Nach dem Aufsetzen bewegten sich Füße und Krallen je nach Oberfläche unterschiedlich. Unser Zeitsignal erfasst nur die Ausrichtung der Füße. Wie sicher ein Graupapagei zugreift, lässt sich daraus nicht ableiten.

## Kürzeres Rutschen auf dem eigenen Ast

Ein Flügelrechteck traf auf den Körper, während beide Füße auf dem Ast standen. Ein naher Griff war frei, doch auf dem geraden Weg dorthin hätte die Neigung des Astes den Schnabel in den Flügel geführt. Die [Kontaktberechnung](src/RoomTravel.cs) verschob den Vogel bisher so weit, bis der Rumpf nach dem Runden wieder auf der ursprünglichen Höhe lag.

In [36 paarweise geprüften Anordnungen](tests/ShiftedSoleChecks.cs) verglichen wir diese Rechnung mit einer Variante, bei der beide Beine den Höhenunterschied ausgleichen können. Sechs Positionen änderten sich, alle in einer Richtung bei 13° Kamerahöhenwinkel. Die Werte zeigen den seitlichen Versatz in physischen Bildschirmpixeln für dieselben drei Flügelpositionen.

| Skalierung | Starre Verschiebung | Mit vorheriger Prüfung beider Beine |
|---|---|---|
| 1× | 180, 180, 180 | 26, 51, 67 |
| 2× | 381, 381, 381 | 52, 102, 134 |

Die [zusätzliche Prüfung](src/ShiftedSoles.cs) berücksichtigt weiterhin Hindernisse am Ziel und auf dem Weg. Sie prüft in Abständen von einem Pixel, ob beide Beine den Ast erreichen und die Zehen von beiden Seiten anliegen können. Am Ziel werden beide Beine und die Eckpunkte der Krallen vorab geprüft. Nur die endgültigen Gelenkwinkel erreichen den sensorischen Schaltkreis. Die Vorprüfung liefert keinen Druckmesswert.

In einer separaten Folge von 14 Bildern pro Skalierung verschob der zweite Kontakt den Rumpf um weitere 25 bzw. 50 Pixel. Beide Füße blieben nach dem Abzug des Flügels am neuen Ort. Die Korrektur erfolgt weiterhin innerhalb eines Bildes. Die Stichproben belegen weder durchgehende Kollisionsfreiheit noch den Verlauf einer Annäherung, eines Fluges oder einer Landung im laufenden Programm.

## Wenn die nächste Beobachtung das Muster bricht

Ein vertrautes Wort steht jedes Mal neben einem neuen. Wie schnell ändert sich die Erwartung, wenn sich der Zusammenhang umkehrt? Bei [Pepperberg und Brezinsky](https://pubmed.ncbi.nlm.nih.gov/1935007/) übertrug Alex einen Größenvergleich auf neue Beispiele. Diese Frage aus *The Alex Studies* gab den Anstoß, das Nachbarwort zu wechseln. In einer [anderen Studie an Tauben](https://pubmed.ncbi.nlm.nih.gov/25227939/) wirkten sich wechselnde Belohnungen bei visuellen und räumlichen Aufgaben unterschiedlich aus. Hier sagen wir nur das Ergebnis eines Detektors voraus. Die Zahlen des Modells stammen aus keiner der beiden Studien.

Die [neue Schätzung](src/SightPatterns.cs) berücksichtigt alle 16 Möglichkeiten, aus den letzten beiden eindeutigen Ergebnissen ein binäres Ergebnis vorherzusagen. Für jede Tabelle gibt es zwei angenommene Fehlerquoten, 1/16 und 1/4. Anfangs erhält die [bisherige Schätzung](#wenn-ein-vertrauter-hinweis-an-aussagekraft-verliert) 80 % des Gewichts, eine Prognose von 50 zu 50 erhält 4 % und jede der 32 Alternativen 0,5 %. Bei 16 weiteren Vorkommen des vertrauten Wortes halbiert sich der Abstand zu diesen Ausgangswerten. Diese Parameter haben wir in Vorversuchen gewählt.

Für jedes Wort, jede Position und jeden Detektor stehen beide Prognosen vor der Bildauswertung fest. Danach multiplizieren wir jedes Gewicht mit der Wahrscheinlichkeit, die die jeweilige Hypothese dem Ergebnis zuwies, und normieren die Summe. Verspätete ältere Ergebnisse zählen im Fehlervergleich, schreiben aber die jüngere Folge nicht um. Bei [älteren Speicherständen](tests/SightTripleChecks.cs) beginnt die neue Rechnung ohne nachträgliche Wertung. Die [Anzeige](src/CareReading.cs) mittelt die Fehler der passenden Klassen je Zeitfenster und zählt jedes Fenster einmal. Die neue Schätzung steuert keine Entscheidung.

**[Synthetischer Vergleich](tests/SightPatternChecks.cs).** In 32 Läufen mit neuen Zufallsfolgen wechselten sich zwei Wörter an zwei Positionen ab. Das Modell lernte durchgehend. Wir werteten die Begegnungen 161 bis 320 aus. Ein kleinerer mittlerer quadratischer Fehler ist besser. Die ersten acht Zeilen zeigen unabhängige Erkennungsraten. „Wechsel“ bezeichnet eine Abweichung vom vorletzten Ergebnis derselben Reihe. Eine einzelne Umkehr folgt auf Begegnung 160. Bei wiederholten Umkehrungen wechselt die Wahrscheinlichkeit zwischen 95 % und 5 %. Die letzte Zeile umfasst acht Läufe pro Tabelle mit 11 % zufällig umgekehrten Ergebnissen. Die letzte Spalte zählt die Läufe mit kleinerem oder größerem Fehler.

| Detektion | Bisher | Mischung | Besser / schlechter |
|---|---:|---:|---:|
| 5 % | 0,048541 | 0,051211 | 0 / 32 |
| 95 % | 0,049826 | 0,052321 | 0 / 32 |
| 25 % | 0,191517 | 0,194139 | 1 / 31 |
| 50 % | 0,253508 | 0,254816 | 3 / 29 |
| 5 % → 50 % | 0,279336 | 0,275006 | 32 / 0 |
| 95 % → 50 % | 0,284564 | 0,279860 | 32 / 0 |
| 5 % → 95 % | 0,114807 | 0,109233 | 32 / 0 |
| 81 % → 17 % | 0,193136 | 0,190306 | 31 / 1 |
| Wechsel 95 % | 0,073572 | 0,069307 | 30 / 2 |
| Wechsel 95 % → 5 % | 0,126965 | 0,113501 | 32 / 0 |
| Wechsel 95 % → 50 % | 0,261430 | 0,263272 | 5 / 27 |
| Umkehr alle 40 | 0,231041 | 0,223360 | 32 / 0 |
| Umkehr, 20 % verdeckt | 0,150063 | 0,141438 | 31 / 1 |
| Umkehr, 50 % verdeckt | 0,176760 | 0,176617 | 13 / 19 |
| Alle 16 Tabellen | 0,145014 | 0,129012 | 96 / 32 |

Ein unklarer Befund unterbricht die Folge. Bei 20 % verdeckten Ergebnissen hatten 2.594 von 4.093 sichtbaren Ergebnissen zwei eindeutige Vorgänger. Über **alle** sichtbaren Ergebnisse sank der Fehler von 0,165753 auf 0,160287. Bei unvollständiger Vorgeschichte blieb die alte Schätzung erhalten. Bei 50 % Verdeckung genügten nur 672 von 2.579 Ergebnissen und der Unterschied verschwand fast (0,198601 auf 0,198564). Bei allen vier konstanten unabhängigen Raten war die bisherige Schätzung besser.

## Wenn ein vertrauter Hinweis an Aussagekraft verliert

Angenommen, nach einem Laut schlug ein visueller Detektor fast immer an. Jetzt sind Treffer und Ausbleiben gleich wahrscheinlich. Wie lange sollte die alte Erwartung bestehen bleiben? Im [vorigen Vergleich](#wenn-sich-die-zuordnung-umkehrt) traten Fehler auf, als ein Muster verschwand. Eine [zweite Schätzung](src/SightRecurrence.cs) zeigt, wann es hilft, die Zuversicht zu senken.

Für jede vollständige Folge zählt die Wahrscheinlichkeit *p*, die das Modell dem später beobachteten Ergebnis vorab zugewiesen hat. Es addiert `ln(2p)` zu einer Summe *E*. Nur für diese Rechnung begrenzt es *p* auf 0,01 bis 0,99. Das Gewicht halbiert sich bei acht weiteren Begegnungen mit dem vertrauten Wort. Verspätete Ergebnisse behalten ihr ursprüngliches Alter. Bei negativem *E* multipliziert das Modell den Abstand der bisherigen Schätzung zu 0,5 mit `exp(2E)`. Die Richtung bleibt erhalten. Bei [älteren Speicherständen](tests/SightTripleChecks.cs) beginnt die Summe bei null.

**[32 neue Folgen je Bedingung](tests/SightRecurrenceChecks.cs).** Zu jedem vertrauten Zeichen kam ein neues. Wir werteten die letzten 160 von 320 Begegnungen aus, insgesamt 5.120 Vorhersagen je Zeile. Kleinere mittlere quadratische Fehler sind besser. Die ersten sieben Zeilen zeigen Trefferquoten bei unabhängigen Ergebnissen. In den nächsten fünf bedeutet „Wechsel“ eine Abweichung vom vorletzten Ergebnis für dasselbe Zeichen an derselben Position. Rechts steht, wie oft die Anpassung gegenüber der bisherigen Schätzung besser oder schlechter abschnitt.

| Treffermuster | Bisher | Angepasst | Besser / gleich / schlechter |
|---|---:|---:|---:|
| 5 % → 50 % | 0,293349 | 0,282850 | 30 / 0 / 2 |
| 95 % → 50 % | 0,292802 | 0,280867 | 32 / 0 / 0 |
| 5 % → 95 % | 0,114032 | 0,117345 | 3 / 0 / 29 |
| 5 % | 0,045097 | 0,045904 | 0 / 10 / 22 |
| 25 % | 0,186698 | 0,189805 | 1 / 0 / 31 |
| 50 % | 0,254507 | 0,254147 | 21 / 0 / 11 |
| 95 % | 0,050795 | 0,051500 | 0 / 9 / 23 |
| 95 % Wechsel → unabhängig 50 % | 0,258861 | 0,258730 | 23 / 0 / 9 |
| 95 % → 5 % Wechsel | 0,120199 | 0,120304 | 0 / 8 / 24 |
| 5 % → 95 % Wechsel | 0,155674 | 0,155459 | 14 / 0 / 18 |
| 95 % Wechsel | 0,076452 | 0,076491 | 1 / 21 / 10 |
| Wechselrate ändert sich alle 40 Begegnungen | 0,224818 | 0,225339 | 7 / 0 / 25 |
| Vorige Ergebnisse verschieden, 5 % Ausnahmen | 0,095988 | 0,095925 | 9 / 3 / 20 |

Am meisten half die Anpassung, wenn eine starke Tendenz verschwand. Selbst dann schnitt ein konstanter Wert von 0,5 mit einem Fehler von 0,25 besser ab als beide Schätzungen. Beim ursprünglichen Problem des verschwundenen Zweischrittmusters war der Gewinn gering. Als seltene Treffer häufig wurden, schadete die Anpassung in 29 Durchläufen. Fehlten bei einer Umkehr 20 % bzw. 50 % der Beobachtungen, änderte sich der Fehler über alle sichtbaren Ergebnisse von 0,15719 auf 0,15743 bzw. von 0,19595 auf 0,19590.

Die [Anzeige](src/CareReading.cs) vergleicht beide Fehler. Keiner steuert eine Reaktion. [Alex’ Übertragung auf unbekannte Beispiele](https://pubmed.ncbi.nlm.nih.gov/1935007/) gab den Anstoß, das begleitende Zeichen jedes Mal zu wechseln. Die Parameter sind Modellannahmen. Die künstlichen Detektordaten belegen kein Wortverständnis.

## Wenn sich die Zuordnung umkehrt

Im [vorigen Versuch](#zwei-frühere-beobachtungen) lernte das Modell vier Vorgeschichten für ein vertrautes Wort an einer bestimmten Position. Nach einer Umkehr dauerte es teils lange, bis dieselbe Folge erneut auftrat. Eine [zweite Schätzung](src/SightRecurrence.cs) fragt jetzt, wie oft das Ergebnis des Detektors mit dem vorletzten übereinstimmte. So können auch Beobachtungen mit verschiedenen Zwischenergebnissen gemeinsam beitragen.

Jede Vorhersage nutzt nur vollständige Folgen für dasselbe Wort, dieselbe Position und dieselbe Detektorklasse. Alle vier Vorkommen des Wortes halbiert sich das Gewicht früherer Beobachtungen. Bei gewichteten Anzahlen von *C* Änderungen in *N* vollständigen Dreierfolgen beträgt die geschätzte Änderungswahrscheinlichkeit (*C* + 0,5) / (*N* + 1). Die Schätzung gewinnt erst Einfluss, wenn ihr quadratischer Fehler über kurze und längere Zeit unter dem der bisherigen Auswertung nach Reihenfolge liegt. Der längere Vergleich berücksichtigt die Unsicherheit und halbiert seine Gewichte alle 32 Vorkommen. Diese Zeiträume sind Modellannahmen. Die [Anzeige](src/CareReading.cs) zeigt die Fehler. Sie steuern weder Bewegung noch Lautäußerung.

**[32 neue Durchläufe je Bedingung](tests/SightRecurrenceChecks.cs).** Zwei vertraute Wörter erschienen an beiden Positionen mit jeweils neuem Begleitwort. Die Prozentwerte geben an, wie wahrscheinlich sich ein Ergebnis vom vorletzten in derselben Reihe unterscheidet. Wir werteten die letzten 160 von 320 Begegnungen aus, also 5.120 Ergebnisse je Zeile. Kleinere mittlere quadratische Fehler sind besser. Die letzte Spalte vergleicht die neue Mischung mit der bisherigen Schätzung an denselben Folgen.

| Muster | Nach Reihenfolge | Nur Wiederkehr | Neue Mischung | Besser / gleich / schlechter |
|---|---:|---:|---:|---:|
| 95 % → 5 % | 0,1571 | 0,1060 | 0,1310 | 32 / 0 / 0 |
| 5 % → 95 % | 0,2646 | 0,0971 | 0,1508 | 32 / 0 / 0 |
| Durchgehend 95 % | 0,0727 | 0,0640 | 0,0682 | 32 / 0 / 0 |
| Wechsel alle 40 Begegnungen | 0,2339 | 0,1920 | 0,2293 | 27 / 0 / 5 |
| Treffer bei verschiedenen Ergebnissen, 5 % Ausnahmen | 0,1131 | 0,2509 | 0,1131 | 0 / 32 / 0 |
| Unabhängig, 5 % Treffer | 0,0548 | 0,1110 | 0,0548 | 0 / 32 / 0 |
| Unabhängig, 50 % Treffer | 0,25415 | 0,27277 | 0,25417 | 0 / 29 / 3 |
| 95 % → unabhängig, 50 % Treffer | 0,2581 | 0,2728 | 0,2594 | 2 / 0 / 30 |

**Die Anpassung brauchte Zeit.** In den ersten 24 Begegnungen nach dem Wechsel von 95 % auf 5 % stieg der Fehler leicht von 0,2779 auf 0,2793. Über die gesamte zweite Hälfte verbesserte sich die Mischung gegenüber der bisherigen Schätzung und unterbot auch die ältere Schätzung mit nur einem Vorgänger (0,1468). Als die Beziehung ganz verschwand, schnitt die Mischung in 30 von 32 Durchläufen schlechter ab als die Auswertung nach Reihenfolge.

**Fehlende Bilder.** Wir blendeten in denselben Durchläufen mit dem Wechsel von 95 % auf 5 % zufällig Ergebnisse aus. Eine Lücke unterbricht die Folge. Bei 20 % Ausfallwahrscheinlichkeit hatten 2.613 von 4.113 sichtbaren Ergebnissen zwei eindeutige Vorgänger. Über alle sichtbaren Ergebnisse sank der Fehler von 0,1754 auf 0,1681. Bei 50 % blieben nur 619 von 2.547 geeignet. Der Mittelwert änderte sich kaum (0,2002 auf 0,2001). Mehr Durchläufe verschlechterten als verbesserten sich.

[Übertragung auf neue Beispiele bei einem Graupapagei](https://pubmed.ncbi.nlm.nih.gov/1935007/) und [Umkehr beim Unterscheiden von Farben bei zwei anderen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29656091/) regten getrennte Vergleiche an. Hier verwenden wir künstliche Zeichen und binäre Detektorergebnisse. Daraus lassen sich weder Sprachverständnis noch die Flexibilität eines Graupapageis ableiten.

## Zwei frühere Beobachtungen

Ein Detektor meldet immer wieder zwei Treffer und anschließend zwei Fehlschläge. Nach einem Treffer sind beide Ergebnisse möglich. Die letzten **zwei** Ergebnisse bestimmen zusammen das nächste. Kann der Speicher diesen Unterschied lernen, wenn das vertraute Wort jedes Mal mit einem neuen Begleitwort vorkommt?

Im [früheren Versuch](tests/PairedSightChecks.cs) wechselte die Zuordnung alle acht Äußerungen bei vier verschachtelten Reihen. Für die ersten 96 Beobachtungen sank der mittlere quadratische Fehler von 0,2643 auf 0,1957. Für die letzten 96 sank er von 0,2522 auf 0,0075. Die Vorhersage erhält weder die Periodenlänge noch eine Regel für das nächste Ergebnis.

[Der neue Speicher](src/SightTriples.cs) trennt vertrautes Wort, Position und Detektorklasse. Für jede der vier möglichen Vorgeschichten schätzt er die nächste Trefferwahrscheinlichkeit. Die Rechnung beginnt mit einem halben Treffer und einem halben Fehlschlag. Als Vergleich fasst sie alle Folgen mit demselben letzten Ergebnis zusammen. Die längere Folge kann erst beitragen, wenn beide Varianten vorkamen und ihre Vorhersagen sowohl diesen Vergleich als auch die bisherige Schätzung übertrafen. Unsichere Vorteile erhalten weniger Gewicht. Für Häufigkeiten und Fehlervergleiche beträgt die Halbwertszeit 32 Vorkommen des Wortes. Ein zusätzlicher Vergleich mit vier Vorkommen als Halbwertszeit kann den Beitrag bei nachlassendem Vorteil reduzieren.

[Beim Erkennen der Wörter](src/SoloVision.cs) stehen die Vorhersagen vor dem neuen Bildergebnis fest. Unklare Klassen, ausstehende Vorgänger, Kamerawechsel oder Neustart unterbrechen die Folge. Verspätete Ergebnisse behalten die ursprüngliche Nummer der Äußerung. Nur Summen bleiben gespeichert. Die [Anzeige](src/CareReading.cs) vergleicht die Fehler an denselben Beobachtungen. Die Vorhersagen steuern keine Handlung.

**[Zufällige Reihenfolge](tests/SightTripleChecks.cs).** In jedem Durchlauf traten zwei Wörter in zwei Positionen mit immer neuen Begleitwörtern auf. Die vier Reihen hatten getrennte Vorgeschichten. Nach den Vorversuchen nutzten wir 32 neue Startwerte und werteten die letzten 160 von 320 Begegnungen bei fortlaufendem Lernen aus. Jede Zeile umfasst 5.120 Ergebnisse. Kleinere mittlere quadratische Fehler sind besser.

| Erzeugung des nächsten Ergebnisses | Bisher | Nur zwei Ergebnisse | Neue Mischung | Durchläufe besser / gleich / schlechter als bisher |
|---|---:|---:|---:|---:|
| Gegenteil des vorletzten Ergebnisses | 0,2528 | 0,0077 | 0,0082 | 32 / 0 / 0 |
| Dasselbe Muster, 5 % Ausnahmen | 0,2530 | 0,0584 | 0,0800 | 32 / 0 / 0 |
| Treffer bei zwei verschiedenen Ergebnissen, 5 % Ausnahmen | 0,2056 | 0,0597 | 0,1017 | 32 / 0 / 0 |
| Gegenteil des letzten Ergebnisses, 5 % Ausnahmen | 0,0595 | 0,0573 | 0,0595 | 0 / 32 / 0 |
| Unabhängig, 50 % Treffer | 0,25456 | 0,26866 | 0,25459 | 0 / 29 / 3 |
| Unabhängig, 5 % Treffer | 0,0503 | 0,0573 | 0,0503 | 0 / 32 / 0 |
| Gegenteil des vorletzten Ergebnisses mit zunächst 95 %, dann 5 % Wahrscheinlichkeit | 0,1421 | 0,1967 | 0,1534 | 0 / 0 / 32 |

**Die Umkehr blieb schwierig.** Ohne den kürzeren Vergleich erreichte der Fehler 0,1593. Die alte Zuordnung abzuschwächen half, doch die Mischung verlor nach der Umkehr in allen 32 Durchläufen gegen die bisherige Schätzung.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) und [Pepperbergs Arbeit mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) geben Anlass, die Übertragung auf unbekannte Beispiele zu prüfen. [Bei Wellensittichen untersuchte man neue Lautfolgen](https://pubmed.ncbi.nlm.nih.gov/27325756/). Hier sind die Wörter künstliche Zeichen und die Beobachtungen binäre Detektorergebnisse. Der Versuch belegt weder Wortverständnis noch abstraktes Denken bei einem Graupapagei.

## Wie lange hält das Muster an?

Angenommen, Stress und Müdigkeit ändern sich viermal in dieselbe Richtung, dann viermal gegenläufig. Nach dem dritten Mal erwarten wir eine Wiederholung, nach dem vierten einen Wechsel. Das letzte Ergebnis allein verrät diesen Unterschied nicht. Ein Geräusch im gleichen Rhythmus könnte scheinbar alles erklären.

Das [Sitzungsgedächtnis](src/BodyOrder.cs) prüft nun für jedes der 21 Messwertpaare, wie oft frühere Folgen desselben Musters über die aktuelle Länge hinausgingen. Nur Folgen mit beobachtetem Anfang und Ende zählen. Messlücken unterbrechen die Folge. Die [Anzeige](src/CareReading.cs) nennt für das ausgewählte Paar die aktuelle Länge und die ungewichteten Anzahlen. Dauert die Folge länger als alle bisherigen, dient wieder allein das letzte Ergebnis als Vergleich. Gibt die Anzeige dann eine Mehrheit an, kennzeichnet sie diese Einschränkung.

Beide Vorhersagen stehen vor dem nächsten Ergebnis fest. Jede abgeschlossene Folge verringert das Gewicht älterer Folgen desselben Musters um 5 %. Wir skalieren beide Schätzungen auf das kleinere Gesamtgewicht und addieren dann pro Kategorie eine halbe Stimme. So entsteht kein Vorteil allein durch häufigere Aktualisierungen. Zusätzlich zu den [bisherigen Prüfungen](#reicht-die-reihenfolge-als-erklärung) muss der Sinnesreiz im Rückblick auch besser abschneiden als der Vergleich anhand der Länge. Diese Werte sind Modellannahmen.

**[Getrennter Vergleich](tests/BodyOrderChecks.cs).** Je acht Durchläufe mit Folgen der Länge 2, 4 und 8 begannen mit 160 regelmäßigen Beobachtungen. Die nächsten 160 pro Durchlauf ergaben 3.840 Vorhersagen je Zeile. Die Spalten zeigen die Zahl richtiger Häufigkeitsaussagen im Verhältnis zu allen angezeigten Aussagen. Ein Strich bedeutet, dass keine erschien. Die letzte Spalte zählt Vorhersagen, bei denen die Folge länger war als alle bisherigen Beispiele.

| Weitere Beobachtungen | Bisherige Prüfung | Mit Länge | Länger als bisher |
|---|---:|---:|---:|
| Feste Folgen bleiben bestehen | 3.840 / 3.840 | — | 0 |
| Reize gemischt, Zusammenhang bleibt | 3.840 / 3.840 | 3.588 / 3.588 | 136 |
| Reize gemischt, Körperwerte folgen dem alten Rhythmus | 110 / 220 | — | 0 |
| Reize gemischt, Zusammenhang kehrt sich um | 2.344 / 2.460 | 2.234 / 2.234 | 128 |
| Beide Reihen unabhängig gemischt | 124 / 241 | 9 / 17 | 145 |

Bei stabilem Zusammenhang entfielen 252 richtige Aussagen. Bei unabhängig gemischten Reihen blieben acht Fehler. Die Zeilen verwenden konstruierte Verläufe mehrfach. Sie belegen weder eine Ursache noch Gefühle eines Vogels. Der Vergleich bleibt auf die Sitzung beschränkt und sendet kein Signal an Bewegung oder Stimmung.

*The Alex Studies* gab den Anstoß, den Transfer bei geänderter Darbietung zu prüfen. Die [Studie zur relativen Größe](https://pubmed.ncbi.nlm.nih.gov/1935007/) untersuchte neue Beispiele beim Graupapagei Alex. In einem [Farbwahlversuch mit vier Tauben](https://pubmed.ncbi.nlm.nih.gov/36650396/) spielten sowohl der zeitliche Ablauf als auch die Rückmeldung zum Ergebnis eine Rolle. Das Modell zählt abgeschlossene Beobachtungen, ohne die verstrichene Zeit zu schätzen.

## Reicht die Reihenfolge als Erklärung?

Ein Ton und ein Gesicht wechseln sich ab. Nach dem Ton verändern sich Stress und Müdigkeit in dieselbe Richtung, nach dem Gesicht in entgegengesetzte Richtungen. Der Reiz sagt das Muster fehlerfrei voraus. Die Kenntnis des letzten Ergebnisses reicht dafür ebenfalls aus. Was geschieht bei einer anderen Reihenfolge?

Das [Sitzungsgedächtnis](src/BodyOrder.cs) vergleicht beide Vorhersagen für jedes Paar von Körperwerten. Eine Tabelle kennt den aktuellen Reiz, die andere nur das letzte abgeschlossene Ergebnis des Paares. Beide lernen aus denselben Übergängen. Jede Zeile beginnt mit je einer halben Stimme für drei Möglichkeiten. Beide Werte ändern sich gleichsinnig, gegenläufig oder mindestens einer bleibt unverändert. Bei jeder erneuten Nutzung der Zeile behalten frühere Beobachtungen 95 % ihres Gewichts. Die halben Startstimmen bleiben erhalten.

[Bei Reizbeginn](src/SensoryCircuit.cs) stehen beide Prognosen fest. Die Auswertung vergleicht sie vor dem Lernen mit demselben späteren Ergebnis. Die [Anzeige](src/CareReading.cs) prüft den Vorteil des Reizes gegenüber der Reihenfolge und berücksichtigt die Streuung der bisherigen Fehlerdifferenzen. Die Mehrheit der aktuellen Reizschätzung muss auch mit der längeren Vorgeschichte übereinstimmen. Fehlt ein Vorgänger, kennzeichnet die Anzeige den Einfluss der Reihenfolge als unbekannt. Fehlende Messwerte unterbrechen die Kette. Der Vergleich bleibt in der Sitzung und beeinflusst weder Stimmung noch Bewegung.

**[Wechsel der Reihenfolge](tests/BodyOrderChecks.cs).** In 16 Durchläufen je Bedingung wechselten sich die Reize während der ersten 160 Episoden strikt ab. Die nächsten 160 Episoden enthielten jeden Reiz 80 Mal. Wir werteten alle 2.560 späteren Episoden je Bedingung bei fortgesetztem Lernen aus. Der Fehler ist die mittlere halbe quadrierte Distanz zur beobachteten Kategorie. Kleinere Werte sind besser. Die letzten Spalten zeigen die Zahl richtiger Häufigkeitsaussagen im Verhältnis zu allen angezeigten Aussagen. Ein Strich bedeutet, dass die Anzeige keine Aussage machte.

| Spätere Episoden | Reizfehler | Reihenfolgefehler | Bisher | Mit Vergleich |
|---|---:|---:|---:|---:|
| Strikter Wechsel bleibt | 0,0016 | 0,0016 | 2.560 / 2.560 | — |
| Gemischte Reize, Zusammenhang bleibt | 0,0016 | 0,2837 | 2.560 / 2.560 | 2.389 / 2.389 |
| Gemischte Reize, Körpermuster wechselt weiter | 0,2875 | 0,0016 | 70 / 164 | — |
| Gemischte Reize, Zusammenhang kehrt sich um | 0,1271 | 0,2833 | 1.617 / 1.707 | 1.503 / 1.503 |
| Reize und Ergebnisse unabhängig gemischt | 0,2844 | 0,2812 | 94 / 189 | 2 / 6 |

Bei erhaltenem Zusammenhang entfielen 171 richtige Aussagen. Nach der Umkehr erschien in den ersten 20 Episoden jedes Durchlaufs keine Aussage. Bei unabhängiger Mischung blieben vier Fehler. Die Beobachtungen stammen aus konstruierten Folgen mit überlappender Vorgeschichte. Sie belegen keine Ursache.

**Gesonderter Kompatibilitätsvergleich.** In 640 simulierten Durchgängen mit Rückmeldungen, fehlenden Messwerten, wiederholten Ergebnissen und Unterbrechungen wurden 577 affektive Episoden erfasst. Alle 640 abgefragten Aktionswerte und der gespeicherte Zustand der sensorischen Schaltung stimmten für diese Eingaben exakt mit der [vorigen Version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/7c53dc801883684f12bba78f655756dd3f7f039b) überein.

Die Frage der Übertragung in *The Alex Studies* gab den Anstoß zum Wechsel der Reihenfolge. [Pepperberg und Brezinsky](https://pubmed.ncbi.nlm.nih.gov/1935007/) untersuchten, wie ein Graupapagei relative Größenurteile auf neue Beispiele übertrug. Stress und Müdigkeit sind hier Simulationsgrößen. Aus dem Versuch lässt sich kein Erleben eines Papageis ableiten.

## Was sagte der Ausgangszustand bereits voraus?

Nach einem Geräusch steigt der Stress, während die Müdigkeit sinkt. Hat das Geräusch die Vorhersage verbessert? Die [Anzeige](src/CareReading.cs) macht die Häufigkeitsangabe jetzt nur dann, wenn die Vorhersage mit dem Reiz auch besser abschnitt als eine Schätzung aus dem anfänglichen Körperzustand.

Der [Vergleich](src/BodyContext.cs) verwendet sieben quadrierte Körperwerte und ihre 21 paarweisen Produkte. Er schätzt die Wahrscheinlichkeit, dass sich zwei Werte gleichsinnig oder gegenläufig ändern oder mindestens einer gleich bleibt. Die Schätzung lernt über alle Sinneskanäle hinweg ohne Kenntnis des Reizes. Bei Reizbeginn halten wir die Koeffizienten fest. Die Ausgangswerte stammen aus dem Moment, in dem eine Entscheidung erfasst wird. Beide Vorhersagen werden vor dem Lernen am selben späteren Ergebnis geprüft. Jede vollständige Episode erhält 95 % des vorherigen Gewichts im gemeinsamen Modell. [Beim Vergleich für jeden Reiz](src/BodyDirections.cs) verlieren ältere Ergebnisse nur bei einer neuen Auswertung dieses Reizes an Gewicht. Frühere Speicherstände behalten ihre Zählungen. Der neue Vergleich beginnt mit neuen Beobachtungen.

**[Stress und Müdigkeit in drei Simulationen](tests/BodyDirectionChecks.cs).** Große Änderungen folgten in allen drei Fällen dem Reiz. Ihre Wahrscheinlichkeit lag bei 0,2. Wir variierten, wovon die häufigeren kleinen Änderungen abhingen. Die Tabelle zählt die Häufigkeitsangaben vor und nach der zusätzlichen Prüfung. Die Fehler beziehen sich auf alle 3.520 ausgewerteten Episoden je Zeile, auch auf solche ohne Angabe. Kleinere Werte sind besser.

| Kleine Änderungen folgten | Bisherige Anzahl | Neue Anzahl | Fehler mit Reiz | Fehler mit Ausgangszustand |
|---|---:|---:|---:|---:|
| Dem Reiz | 399 | 364 | 0,1668 | 0,2631 |
| Dem anfänglichen Durst | 70 | 0 | 0,2475 | 0,0938 |
| Der Kombination aus Hunger und Durst | 47 | 0 | 0,2475 | 0,0977 |

Im ersten Fall hielt die strengere Prüfung ebenfalls 35 Angaben zurück. Von den 364 verbleibenden Vorhersagen trafen 279 auf das nächste Ergebnis zu. Diese Zahlen stammen aus künstlichen Folgen. Die Rechnung ändert weder die simulierte Stimmung noch die Entscheidung.

**Separate Prüfung der Übertragung.** Angeregt durch *The Alex Studies* und [die Untersuchung zur relativen Größe von Pepperberg und Brezinsky](https://pubmed.ncbi.nlm.nih.gov/1935007/) hielten wir vier neue Kombinationen aus dem Training heraus. Die quadrierten Werte für Hunger und Durst lagen im Training bei 0,32 oder 0,68 und in der Prüfung bei 0,40 oder 0,60. Dieselben Vorhersagen ergaben einen Fehler von 0,1195 bei unverändertem Zusammenhang und 0,4281 bei Umkehrung. Die Studie zur relativen Größe liefert keine Kalibrierung des Emotionsmodells.

## Große und häufige Veränderungen

Nach einem Geräusch steigen Stress und Müdigkeit manchmal gemeinsam stark an. Meistens steigt jedoch ein Wert leicht und der andere sinkt leicht. Welches Muster soll die Anzeige beschreiben?

Die [bisherige Schätzung](src/BodyCoupling.cs) gibt großen Veränderungen mehr Gewicht. Die [neue Gedächtnisspur](src/BodyDirections.cs) schätzt zusätzlich, wie oft sich zwei Werte gleichgerichtet oder gegenläufig ändern oder mindestens einer unverändert bleibt. Jede abgeschlossene, auswertbare Episode erhält zunächst eine Stimme. Jede weitere Episode zum selben Reiz multipliziert frühere Stimmen mit 0,95. Für die Vorhersage bekommt jede Kategorie eine halbe Startstimme. Selbst kleinste Änderungen zählen. Ältere Speicherstände liefern keine nachträglichen Stimmen.

Die [Anzeige](src/CareReading.cs) wählt das Wertepaar weiterhin nach der Stärke der Veränderungen aus. Die Häufigkeit erscheint nur bei klarer Mehrheit und wenn die bisherigen Vorhersagen für diesen Reiz sowohl eine Gleichverteilung als auch eine gemeinsame Schätzung über alle Reize übertrafen. Die Vorhersagen stehen bei Reizbeginn fest. Ihre Fehler werden vor dem Lernen berechnet. Daraus lässt sich keine Ursache ableiten. Die Tabelle unten zeigt diesen früheren Vergleich vor der zusätzlichen Prüfung des Ausgangszustands.

**[Stress und Müdigkeit in simulierten Verläufen](tests/BodyDirectionChecks.cs).** Große Änderungen der quadrierten Werte hatten den Betrag 0,18 und das Lerngewicht 1. Kleine Änderungen hatten den Betrag 0,02 und das Gewicht 0,08. Bei jedem Reiz kehrte sich die Beziehung zwischen den beiden Richtungen mit der Größe der Änderungen um. Pro Bedingung werteten wir die letzten 220 Episoden aus 16 Durchläufen aus. Die beiden mittleren Spalten zählen richtige Richtungen in **denselben Episoden mit beiden Anzeigen**. Die letzte Spalte verwendet alle 3.520 Episoden und die halbe Summe der quadrierten Wahrscheinlichkeitsfehler über drei Kategorien. Kleinere Werte sind besser.

| Wahrscheinlichkeit großer Änderungen | Beide Anzeigen | Stärke richtig | Häufigkeit richtig | Fehler je Reiz / gemeinsam |
|---|---:|---:|---:|---:|
| 12,5 % | 125 | 11 | 114 | 0,1019 / 0,2516 |
| 25 % | 770 | 194 | 576 | 0,1877 / 0,2524 |
| 50 % | 32 | 12 | 20 | 0,2550 / 0,2534 |
| 75 % | 1.056 | 762 | 762 | 0,2011 / 0,2525 |
| 87,5 % | 3.107 | 2.685 | 2.685 | 0,1216 / 0,2513 |

Bei gleichen Chancen gab es keine echte Mehrheit. Trotzdem ließ der Filter 32 Ergebnisse durch. Die gemeinsame Schätzung hatte insgesamt den kleineren Fehler. In einer weiteren Kontrolle blieb der Stress bei kleinen Änderungen nach einem der Reize konstant. In den 809 Episoden mit beiden Anzeigen für diesen Reiz traf die Häufigkeit 620 Ergebnisse und die Stärke 189.

[Eine Studie an Graupapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) maß Corticosteronmetaboliten in den Ausscheidungen. Der simulierte Stresswert ist daran nicht kalibriert. Die Rechnung prüft die Erinnerung an Körperwerte und ändert weder Stimmung noch Entscheidungen.

## Wenn sich die Häufigkeit von Wechseln ändert

Die [bisherige Schätzung](#was-die-letzte-sichtung-beiträgt) hielt zu lange am alten Muster fest. Eine [kurze Gedächtnisspur](src/SightChanges.cs) erfasst nun, wie oft auf einen Treffer eine Nichtentdeckung folgt oder umgekehrt. Sie fasst beide Richtungen für dasselbe Wort, dieselbe Position und dieselbe Objektklasse zusammen. Das Gewicht halbiert sich nach vier weiteren Vorkommen des Wortes. Auch der Abstand bis zur nächsten Vorhersage zählt. Bei verspäteten Kameradaten gilt der ursprüngliche Zeitpunkt des Hörens.

Beide Schätzungen stehen vor der Auswertung fest. Die kurze Spur erhält mehr Gewicht, wenn ihre Abweichungen von der längeren Schätzung deren Fehler vorhersagen. Von der Summe der entsprechenden Produkte ziehen wir den größten positiven Beitrag ab. Wir teilen durch die volle Summe der quadrierten Abweichungen plus 0,25 und begrenzen das Gewicht auf [0, 1]. Eine einzelne günstige Beobachtung reicht somit nicht aus. Gespeichert werden nur zusammengefasste Werte. Die [Anzeige](src/CareReading.cs) vergleicht dieselben Beobachtungen. Die Berechnung steuert keine Handlung.

**[Unregelmäßige Begegnungen](tests/IrregularSightChecks.cs).** Zwei bekannte Wörter kamen in beiden Positionen in zufälliger Folge vor, jeweils mit einem neuen Begleitwort. Jede der vier Folgen konnte sich unabhängig ändern. Nach ersten Versuchen nutzten wir 32 neue Startwerte und werteten jeweils die letzten 120 von 240 Begegnungen bei fortlaufendem Lernen aus. Jede Zeile zeigt die mittleren quadratischen Fehler bei 3.840 Ergebnissen. Kleinere Werte sind besser. In den letzten zwei Kontrollen war das Ergebnis vom vorherigen unabhängig.

| Wechselwahrscheinlichkeit vor und nach der Hälfte | Bisher | Nur kurze Spur | Mischung ohne Abzug | Neue Mischung | Durchläufe besser als bisher |
|---|---:|---:|---:|---:|---:|
| 95 % → 5 % | 0,1706 | 0,1110 | 0,1405 | **0,1534** | 32/32 |
| 5 % → 95 % | 0,3147 | 0,1142 | 0,1593 | **0,2040** | 32/32 |
| 95 % → 95 % | 0,0624 | 0,0708 | 0,0625 | **0,0622** | 24/32 |
| Unabhängig, 50 % Treffer | 0,2553 | 0,2729 | 0,2578 | **0,2560** | 7/32 |
| Unabhängig, 5 % Treffer | 0,0505 | 0,0941 | 0,0525 | **0,0507** | 0/32 |

In den ersten 24 Begegnungen nach dem Anstieg der Wechselhäufigkeit lag der Fehler der bisherigen Schätzung bei 0,3903, der neuen Mischung bei 0,3685 und der kurzen Spur allein bei 0,2687. Ohne Abzug des stärksten Beitrags erreichte die Mischung 0,3414, machte jedoch in beiden unabhängigen Kontrollen größere Fehler. Bei seltenen unabhängigen Treffern war die neue Mischung **in keinem Durchlauf besser als die bisherige Schätzung**. Im [früheren Versuch mit fester Reihenfolge](tests/SightTransitionChecks.cs) und seltener werdenden Wechseln sank der Fehler von 0,1898 auf 0,1765. Ohne das vorherige Ergebnis lag er mit 0,1465 noch niedriger.

Die Parameter und Detektorergebnisse stammen aus der Simulation. [Eine Studie zum Umlernen](https://pubmed.ncbi.nlm.nih.gov/29656091/) bei zwei anderen Papageienarten untersuchte das Verhalten bei der Unterscheidung von Farben. Sie liefert weder eine Zeitkonstante für das Modell noch einen Nachweis von Wortverständnis bei Jako.

## Was die letzte Sichtung beiträgt

Im [früheren Versuch](#ein-vertrautes-wort-in-wechselnden-paaren) kam jedes der beiden vertrauten Wörter pro Viererblock an beiden Positionen vor, immer mit neuen Begleitwörtern. Vertauschten wir die Zuordnung nach jedem Block, wechselte das Detektorergebnis für jedes vertraute Wort an jeder Position. Das Modell kennt weder die Blocknummer noch den Wechselplan.

Das [neue Gedächtnis](src/SightTransitions.cs) vergleicht zwei Trefferquoten aus denselben Beobachtungen. Eine unterscheidet, ob beim vorherigen geeigneten Paar für dieses Wort an derselben Position ein Treffer vorlag. Die andere fasst alle Fälle zusammen. Die Differenz kann die bisherige Schätzung korrigieren, wenn sie die Fehler **beider** Ausgangswerte vorhersagen half. Bei stark streuenden Ergebnissen fällt die Korrektur kleiner aus. Der Filter ist kein Signifikanztest.

Der Vergleich steht bei der Worterkennung fest. Fehlt das frühere Ergebnis, ist es unklar oder steht es noch aus, gilt die bisherige Schätzung. Eine verspätete Meldung überschreibt kein neueres Ergebnis. Das letzte Erkennungsmerkmal gilt nur in derselben Sitzung und Kameraserie. Dauerhaft bleiben Zähler und gewichtete Summen. Die [Anzeige](src/CareReading.cs) vergleicht beide Schätzungen anhand derselben Beobachtungen. Daraus entstehen keine Handlungsbefehle.

| [Simulierte Zuordnung](tests/PairedSightChecks.cs) · erste 96 Beobachtungen | Bisheriger mittlerer quadratischer Fehler | Mit dem vorherigen Ergebnis |
|---|---:|---:|
| Wechsel alle vier Beobachtungen | 0,2652 | 0,0853 |
| Wechsel alle acht Beobachtungen | 0,2643 | 0,2643 |

Das zweite Muster erfordert mehr Vorgeschichte. Auf dasselbe vorherige Ergebnis kann beides folgen. Die Tabelle enthält auch die ersten Beobachtungen ohne Vorgänger.

**Wenn die Wechselhäufigkeit sinkt.** In [16 weiteren Folgen je Bedingung](tests/SightTransitionChecks.cs) wechselte die Zuordnung während der ersten 96 Beobachtungen an jeder Blockgrenze mit einer Wahrscheinlichkeit von 0,95. Wir werteten die nächsten 96 aus, während das Lernen weiterlief. Die letzte Spalte verwendet allein die bedingte Trefferquote.

| Spätere Wechselwahrscheinlichkeit | Bisherige Schätzung | Korrigierte Schätzung | Bedingte Quote |
|---|---:|---:|---:|
| 0,95 | 0,2529 | 0,0518 | 0,0390 |
| 0,50 | 0,2486 | 0,2689 | 0,3482 |
| 0,05 | 0,1465 | 0,1898 | 0,3820 |

Bei seltenen Wechseln war die Korrektur in allen 16 Folgen schlechter als die bisherige Schätzung. Der Einfluss des zuvor zuverlässigen Zusammenhangs hielt zu lange an. Bei häufigen Wechseln schnitt die einfache bedingte Quote besser ab als die Korrektur.

[Van Horik und Emery](https://pubmed.ncbi.nlm.nih.gov/29656091/) untersuchten wechselnde Farbzuordnungen bei zwei neotropischen Papageienarten. Wie sich frühere Erfahrungen auf neue Beispiele übertragen, ist auch eine Frage aus [*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20). Wir prüfen Vorhersagen für Detektormeldungen in Software. Daraus lässt sich die kognitive Flexibilität von Graupapageien nicht bestimmen.

## Ein vertrautes Wort in wechselnden Paaren

Der Objektdetektor meldete abwechselnd eine ausbleibende Erkennung und einen Treffer. Wir änderten, welches vertraute Wort zum jeweiligen Ergebnis gehörte. Das Begleitwort war jedes Mal neu. Konnte das Modell die Umkehr trotz unveränderter Trefferquote erkennen?

Das [Gedächtnis für Wortpaare und Sichtungen](src/PairedSight.cs) unterscheidet, ob das vertraute Wort zuerst oder zuletzt kam. Pro geeigneter Objektklasse vergleicht es die [bisherige Schätzung](src/SoloVision.cs), die Trefferquote der früheren Paare an dieser Position, eine stärker auf die jüngste Vergangenheit gewichtete Quote und die Quote an der anderen Position. Jede Quote beginnt rechnerisch mit je einem halben Treffer und Fehltreffer. Fehlen Daten, gilt die bisherige Schätzung. Die vier Gewichte sind proportional zu exp(−2 × zeitlich gewichteter Summe der quadratischen Fehler).

Für die jüngeren Beobachtungen halbiert sich das Gewicht nach vier unabhängigen Vorkommen des vertrauten Wortes, für die Fehler nach 32. Bezugspunkt ist das jüngste Vorkommen mit geklärtem Ergebnis. Auch verspätete Kameradaten behalten die ursprüngliche Reihenfolge der gehörten Wörter. Die Schätzung steht bei der Worterkennung fest. Fehlende Beobachtungen und ungeklärte Klassen zählen nicht als Ergebnis. Die Zeitspannen sind Modellannahmen. Alte Daten erhalten keine nachträglich erfundene Reihenfolge.

| [Simulation](tests/PairedSightChecks.cs) · mittlerer quadratischer Fehler | Bisher | Alle Paare an dieser Position | Jüngere Paare | Gewichtete Mischung |
|---|---:|---:|---:|---:|
| Erste 96 Begleitwörter | 0,0537 | 0,0123 | 0,0226 | 0,0169 |
| Nächste 96 mit umgekehrter Zuordnung | 0,4554 | 0,5050 | 0,0876 | 0,1215 |
| Letzte 96 mit ursprünglicher Zuordnung | 0,1901 | 0,1707 | 0,0876 | 0,0876 |
| Getrennter Lauf, Wechsel alle vier Beobachtungen, erste 96 | 0,2589 | 0,2820 | 0,3276 | 0,2652 |

**Grenzen.** In zwölf Zufallsfolgen mit 80 % Übereinstimmung kehrten wir die Zuordnung nach 96 Beobachtungen um und werteten die folgenden 96 aus. In allen zwölf schlug die Mischung die bisherige Schätzung. Mit 0,2282 lag ihr Fehler über den 0,1948 der jüngeren Paare. Bei rein zufälliger Zuordnung half die Mischung nur in drei von zwölf Folgen. Ihr Fehler von 0,2555 lag auch über den 0,2500 einer konstanten Schätzung von 0,5.

Die [Anzeige](src/CareReading.cs) mittelt die Fehler der Objektklassen pro Beobachtung und gewichtet jede Beobachtung gleich. Sichtungen rund um die Sprache können schon vor der Worterkennung liegen. Diese Statistik speichert keine Aufnahmen oder Kennungen der Begleitwörter und gibt keine Handlungen vor.

Die Frage zum Kontext geht auf [*The Alex Studies*, Kapitel 14](https://ereader.perlego.com/1/book/1812692/20) und [Pepperberg und Wilcox zum Erlernen von Farbbezeichnungen für bereits benannte Gegenstände](https://pubmed.ncbi.nlm.nih.gov/10994837/) zurück. Der Vergleich liefert keinen Nachweis für Sprachverständnis.

## Wenn Stress und Müdigkeit sich gemeinsam verändern

Nach einem Geräusch steigen Stress und Müdigkeit einmal gemeinsam und sinken beim nächsten Mal gemeinsam. Nach einem anderen Reiz entwickeln sie sich gegenläufig. Im Mittel kann sich bei jeder Messgröße beides aufheben. Bleibt der Zusammenhang erkennbar?

Das [Körpergedächtnis](src/BodyCoupling.cs) speichert für alle 21 Paare der sieben Messgrößen das Produkt zweier Veränderungen **aus derselben Episode** als laufenden Mittelwert. Jede Veränderung ergibt sich aus dem Quadrat des Anfangswerts abzüglich des Quadrats des Endwerts. Bei gleichem Vorzeichen ist das Produkt positiv. Größere Veränderungen wiegen schwerer. Die [Anzeige](src/CareReading.cs) kann den am stärksten ausgeprägten hinreichend gestützten Zusammenhang zeigen. Sie löst keine Handlung aus.

Beim Einsetzen des Reizes halten wir die Schätzungen fest. Für jedes spätere Ergebnis vergleichen wir den quadratischen Fehler mit der besten von fünf Alternativen in dieser Episode. Dazu gehören null, der Schätzwert der anderen Reize, das Produkt der beiden Einzelmittel für diesen Reiz und [zwei Schätzungen aus den Körperwerten zum Zeitpunkt der Entscheidung](src/BodyContext.cs). Die eine multipliziert zwei Vorhersagen. Die andere sagt das Produkt direkt vorher. Erst nach dem Vergleich lernt das Modell weiter. Für die Anzeige prüfen wir die Streuung des Produkts und des Fehlervorteils. Diese Filter schließen Zufallstreffer unter 21 Paaren nicht aus.

| [Künstlicher Verlauf](tests/BodyCouplingChecks.cs) | Episoden mit Anzeige von 3.520 |
|---|---:|
| Nur der Reiz verrät den Zusammenhang | 3.520 |
| Nach beiden Reizen besteht derselbe Zusammenhang | 0 |
| Die Vorzeichen variieren unabhängig | 0 |
| Der anfängliche Durst verrät den Zusammenhang | 0 |
| Zwei Anfangswerte verraten beide Einzelrichtungen | 0 |
| Zwei Anfangswerte zusammen verraten nur den Zusammenhang | 0 |

Pro Zeile zählten wir die letzten 220 Ereignisse in 16 Folgen zu je 320. Keine Einzelrichtung erfüllte die Anzeigekriterien. Beim Durstbeispiel lag der mittlere quadratische Fehler beim Multiplizieren der Einzelvorhersagen aus den Körperwerten bei 0,000812. Die direkte Schätzung des Produkts senkte ihn auf unter 0,000000000001. Der Reiz brachte keinen messbaren Vorteil.

**Grenze der Übertragung.** Die Unterscheidung zwischen vertrauten und neuen Beispielen in *The Alex Studies* und [Pepperbergs Studie mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) regte eine weitere Prüfung an. Wir halbierten die Beträge beider Veränderungen von 0,18 auf 0,09. Bei 64 Beispielen ohne weiteres Lernen stimmte das Vorzeichen immer. Das vorhergesagte Produkt war jedoch viermal zu groß. Was ein Graupapagei empfindet, bleibt offen. Aus alten Daten ergänzen wir keine fehlenden Paarungen.

## Welcher Fuß trägt zuerst Gewicht?

Das [Flugmodell](src/BirdMotion.cs#L482-L514) weist dem linken Fuß den früheren Kontakt zu. Die [beiden Zeitpunkte](src/FlightMotor.cs#L127-L128) liegen bei 86,5 und 88,7 Prozent der Flugdauer. Bei zwei Sekunden Flugzeit beträgt der Abstand **44 ms**. Das fiel uns auf, als wir den Druckanteil des linken Fußes bei der ersten positiven Messung aus den vorherigen Beinsignalen vorhersagen wollten.

Wir berechneten [alle 20 gerichteten Strecken](tests/HockReturnChecks.cs) zwischen fünf lokalen Positionen jeweils einmal. Ein Beobachter erhielt jedes Bild, der zweite jedes vierte Bild **derselben Bewegung**. Beide Uhren starteten bei Flugphase null.

| Abtastung | Erneute Belastung ab Flugbeginn | Anteil links | Beispiele pro Strecke |
|---|---:|---:|---:|
| 40 Hz | 1,750 s | immer 100 % | 1 |
| 10 Hz | 1,800 s | 96,98–97,94 % | 1 |

Bei 40 Hz sagte der Mittelwert ab dem zweiten Versuch jedes Ergebnis richtig voraus. Bei 10 Hz war der zweite Fuß bei der ersten Messung bereits belastet. Daraus lässt sich weder eine erlernte Vorliebe noch eine Aussage über Landungen neben Juli ableiten. [Versuche mit Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) erfassten Bewegung und Kräfte getrennt. Sie belegen diese Reihenfolge oder Zeitspanne bei Graupapageien nicht.

**Was das Modell lernt.** Wenn eine gemessene Belastung wegfällt, vergleicht der [Sitzungsspeicher](src/HockReturn.cs) die Impulse der Schaltzellen [beider Beine](biology.de.md#ein-beinsignal-im-flug). Nach jeweils 250 ms ohne gemessenen Druck entsteht eine neue Prognose. Von der Differenz zwischen Öffnen und Schließen links ziehen wir die entsprechende Differenz rechts ab. Bei verspäteter Abtastung zählen nur Impulse bis zur Zeitgrenze. Nur die letzte Prognose vor der erneuten Belastung kann einmal in die Rechnung eingehen. Eine spätere gültige Beobachtung bestätigt das Ergebnis. Messlücken unterbrechen die Folge.

Die [Anzeige](src/CareReading.cs) vergleicht den gewichteten Mittelwert mit einer linearen Schätzung aus derselben Vorgeschichte. Nach jedem bestätigten Beispiel bleiben 95 % des vorherigen Gewichts erhalten. Die Steigung erhält eine Ridge-Strafe von eins. Fehlt bei Signal oder Ergebnis die nötige Streuung, weist die Anzeige darauf hin. Die Rechnung gibt keine Bewegungsbefehle.

**Übertragung auf ein neues Beispiel.** Angeregt durch *The Alex Studies* und die [Studie von Pepperberg und Brezinsky](https://pubmed.ncbi.nlm.nih.gov/1935007/) hielten wir eine neue Kombination bis nach 64 synthetischen Beispielen zurück. Anfangs änderte sich ein Winkel ausgehend von 90° um ±10°, der andere blieb gleich. Der linke Anteil wechselte zwischen 34 und 66 %. Im neuen Paar änderten sich beide Winkel gegenläufig um 8°. Der Anteil lag bei 26 oder 74 %. Wir prüften beide Zuordnungen und beide Vorzeichen.

Der mittlere Schätzwert verfehlte den Anteil um 23,59–24,41 Prozentpunkte. Der Fehler mit Gelenksignalen lag bei rund 0,08 Punkten, solange der konstruierte Zusammenhang galt, und bei **47,92 Punkten** nach seiner Umkehr. Bei einer getrennten Umkehr mit den ursprünglichen Bewegungen lag der Mittelwert 14 Mal näher, die Gelenkprognose danach 22 Mal. Diese Zahlen beschreiben die konstruierte Lernaufgabe.

## Wo die Krallen die Rinde berühren

Bei einer seitlichen Verschiebung des ganzen Vogels folgten die Füße einer geraden Linie. An einer Krümmung konnten Krallen im Holz verschwinden. Jetzt bleiben in der [Standpose](src/ShiftedSoles.cs) die verschobenen Hüften und die seitliche Lage jedes Fußes erhalten. Jeder Fuß passt sich an Höhe, Tiefe und Radius des eigenen Astes an seiner Stelle an.

In [36 simulierten Anordnungen](tests/ShiftedSoleChecks.cs) prüften wir dieselbe Korrektur jeweils mit und ohne Anpassung des Halses bei Kontakt. In **allen 72 Vergleichen** lag vorher mindestens ein Eckpunkt einer Kralle im modellierten Holz. Danach fanden wir **keinen**. Wir prüften auch die Längen der Beinglieder, die Verbindungen der Zehen und beide Kontaktschatten. Einzelne Eckpunkte erfassen nicht jede mögliche Überschneidung zweier Flächen.

Das [Gelenkmodell](src/Plumage.cs) übernimmt beide Beine gemeinsam. Von [250 weiteren Haltungen](tests/BarkReachChecks.cs) passten 234. In elf Fällen reichte nur ein Bein bis zum Ast, in fünf ragte eine Kralle über das Astende hinaus. Auch wenn [nur ein Fuß blockiert war](tests/BarkPlacementChecks.cs), blieben beide Beine in ihrer ursprünglichen Haltung. Die sichtbare und die geteilte Geometrie nutzen dieselben Gelenktransformationen.

Aus der angepassten Haltung folgt kein Druckmesswert. Bei der nachträglichen Anpassung blieben die sechs langen Verschiebungen bestehen. Die Prüfung betrifft den Stand. Flug und Landung im laufenden Betrieb bleiben ungeprüft.

## Reicht der Hals allein aus?

Bei den [sechs langen Verschiebungen](#ein-langer-rutsch-auf-einem-gebogenen-ast) überschritt bereits die Untergrenze der nötigen Auslenkung entlang des gebogenen Astes die bisherige Grenze des Halsmodells.

| Skalierung | Gerade | Gebogener Ast | Modellgrenze |
|---|---:|---:|---:|
| 1× | 3,44 px | 6,00–8,99 px | 5,37 px |
| 2× | 6,87 px | 12,05–18,14 px | 10,75 px |

Flügelprojektion und Kopforientierung bleiben fest. Die [Berechnung](src/HeadContact.cs) geht für Scheitel und Schnabel getrennt vom unbelasteten Kopf aus. Auf jedem geraden Teilstück ändern sich die Abstände zu den Kontaktgrenzen linear. Wir prüfen die Enden und alle Stellen, an denen zwei Abstände ihre Reihenfolge tauschen. Der größere der beiden Einzelwerte liefert eine Untergrenze, denn Kopf und Schnabel müssen gleichzeitig frei bleiben. Ein Wert innerhalb der Grenze garantiert noch keinen freien Weg. [512 Geometrien](tests/NeckAfferentChecks.cs) prüften das Ergebnis zusätzlich mit festen Positionen, umgekehrter Richtung und unterteilten Strecken.

In allen sechs [simulierten Szenen](tests/ShiftedSoleChecks.cs) betrug die angewandte Verschiebung 0,03437 Modelleinheiten nach oben. Der [sensorische Schaltkreis für den Hals](biology.de.md#ein-signal-aus-dem-hals) verzeichnete in 75 ms je fünf ankommende Impulse und einen Impuls der Schaltzelle. Die größeren hypothetischen Werte flossen nicht ein. Anschließend [prüften wir die Beine vor der Platzierung](#kürzeres-rutschen-auf-dem-eigenen-ast).

## Ein langer Rutsch auf einem gebogenen Ast

Die ursprüngliche [Kontaktberechnung](src/RoomTravel.cs) kann einen sitzenden Vogel seitlich versetzen, wenn das Rechteck eines fremden Flügels ihn wiederholt überdeckt. Für [36 künstliche Anordnungen](tests/ShiftedSoleChecks.cs) nutzten wir den projizierten Körper und die übliche Berechnung der Halsbelastung. Wir variierten Kamerahöhenwinkel, Skalierung, Richtung und Flügelreichweite. Auf derselben Seite prüften wir die Stelle, die dem ursprünglichen Griff horizontal einen Pixel näher lag.

| Was geschah an dieser näheren Stelle? | Fälle |
|---|---:|
| Der Rumpf überlappte das Flügelrechteck noch | 18 |
| Der Kopf überlappte es noch | 12 |
| Die Stelle war frei. Die Wegprüfung schloss sie aus | 6 |

Alle sechs Fälle traten in einer Richtung bei 13° auf. Die Verschiebung betrug **180 Pixel bei 1× und 381 physische Pixel bei 2×**. Auf dem kürzeren Weg schnitt der Schnabel jeweils das Flügelrechteck. Die gewählten Endpunkte lagen nach der Rundung auf gleicher Höhe. Die Gerade blieb frei. Folgte die Rechnung zwischen denselben Pixeln dem Ast, überlappte der Schnabel das Rechteck in allen sechs Fällen, der Scheitel in vier.

Der [Wegvergleich](src/RailTrace.cs) hält Hals und Flügel fest und prüft jedes Teilstück am Ast mit [getrennten Umrissen von Scheitel und Schnabel](src/HeadContact.cs). Die [Beinprojektion](src/LegProjection.cs) fand auf den 36 geraden Wegen keine zusätzlichen Überschneidungen zwischen freien Endpunkten. Ein [schmaler Teststreifen](tests/LegProjectionChecks.cs) erfasste ein Bein nur dazwischen.

Es sind mögliche Wege in der Bildschirmprojektion. Wir haben dabei weder einen Flug im laufenden Programm beobachtet noch Druck gemessen. Die Anzeige lässt Wegwahl, Griff und Entscheidungen unverändert. Anschließend untersuchten wir die Grenzen der passiven Halsbewegung.

## Wenn der Detektor stumm bleibt

Der Detektor meldete dieselbe Objektklasse in allen 16 eindeutigen Zeitfenstern zum einzeln gehörten Wort X und in keinem der 16 zu Y. Bisher konnte nur X bei einem neuen Begleitwort eine Schätzung für diese Klasse liefern. Das [Modell der visuellen Verknüpfungen](src/SoloVision.cs) berücksichtigt nun auch die niedrigere Rate bei Y. Ausgehend von der gemeinsamen Rate 1/2 ergeben sich nach Abschwächung der Abweichung 5/6 für X und 1/6 für Y. Ein Gegenstand außerhalb des Sichtfelds kann weiterhin vorhanden sein.

Fehlende Kameradaten liefern keine Evidenz. Für unklare Bilder prüfen wir beide Extremfälle. Bleibt die Richtung des Unterschieds erhalten, wenn alle unklaren Beobachtungen bei Y als Treffer gelten und alle anderen als Fehlschläge? Was passiert bei umgekehrter Zuordnung? Bei Gleichstand oder Richtungswechsel entfällt der Vergleich. Der erste spätere Treffer beim allein gehörten Wort übernimmt die bisherige Fehlerbilanz. Eine schon abgegebene Prognose bleibt unverändert.

[Die Prüfung](tests/SoloContrastChecks.cs) umfasste alle 315 Aufteilungen von vier Zeitfenstern für ein Wort und fünf für andere Wörter in Treffer, eindeutige Fehlschläge und unklare Bilder. In jeweils 65 Fällen stand die Richtung fest. Damit kamen 34 zuvor ausgeschlossene Fälle ohne Treffer hinzu. 76 Vergleiche entfielen, weil ihr Ergebnis von den unklaren Bildern abhing.

Bei gleicher Vorgeschichte variierten wir die Meldungen für 96 neue Begleitwörter je Bedingung. Ein kleinerer mittlerer quadratischer Fehler ist besser. Die Kombination berücksichtigt frühere Fehler an der jeweiligen Wortposition und die [Übertragung von der anderen Position](#ein-wort-mit-neuer-begleitung).

| Meldung bei Wortpaaren mit Y | Gemeinsame Rate | Y allein | Kombination |
|---|---:|---:|---:|
| Nie | 0,2500 | 0,0278 | 0,0408 |
| An jeder Position in der Hälfte der Fälle | 0,2500 | 0,3611 | 0,2556 |
| Nur wenn Y an zweiter Stelle stand | 0,2500 | 0,3611 | 0,1586 |
| Immer | 0,2500 | 0,6944 | 0,2581 |

Bei vollständiger Umkehr der Zuordnung blieb die Kombination schlechter als die gemeinsame Rate. [Pepperberg untersuchte, wie Alex das Fehlen einer Gemeinsamkeit oder eines Unterschieds zwischen Gegenständen angab.](https://pubmed.ncbi.nlm.nih.gov/16812572/) Unsere Simulation prüft eine engere Frage zu fehlenden visuellen Hinweisen. Daraus lässt sich kein Verständnis von Abwesenheit ableiten. Die Berechnung wählt weder Äußerungen noch Bewegungen aus.

## Wenn dem deutlichsten Reiz keine Änderung folgt

Die [sensorische Spur](src/SensoryCircuit.cs) gewichtet auffällige Reize stärker, wenn zwischen Reiz, Wahl und Ergebnis wenig Zeit vergeht. Für jede der sieben Körpergrößen führt das [Körpergedächtnis](src/BodyOutcomes.cs) nun eine zweite Auswertung. Beide verwenden dieselben beim Reizbeginn festgehaltenen Prognosen und denselben späteren Messwert. Frühere Beiträge erhalten bei jeder Auswertung den Faktor 0,95. Als Vergleich dient die jeweils bessere Schätzung aus unverändertem Zustand und Vorhersage anhand der übrigen Reize. Nur die zweite Auswertung gewichtet die Fehlerdifferenz zusätzlich nach der sensorischen Spur. Die [Lernrate](src/AffectiveMemory.cs) bleibt gleich.

In [16 synthetischen Verläufen](tests/BodyCreditChecks.cs) blieb der Stress bei einem von acht Reizpaaren pro Block gleich. Bei den übrigen sieben änderte sich der quadrierte Stresswert für die beiden Reize um jeweils 0,15 in entgegengesetzte Richtungen. Um den Einfluss der Position zu prüfen, gaben wir einem Paar das Gewicht 1 und den übrigen 0,08. Jeder Verlauf umfasste 320 Paare. Wir zählten ab dem 101. Paar. Ein unveränderter Wert galt bei beiden Richtungsprognosen als Fehler.

| Paar mit vollem Gewicht | Richtige Richtungen unter den angezeigten Prognosen | Richtige Richtungen unter den zusätzlich bestätigten Prognosen |
|---|---:|---:|
| Paar ohne Änderung | 6.130 / 7.010 | 18 / 86 |
| Nächstes Paar im Block, nach dem letzten wieder das erste | 6.160 / 7.040 | 6.160 / 7.040 |

Eine Auswahl nach der zweiten Auswertung würde im ersten Fall 6.112 richtige Prognosen verwerfen. Bei Reizbeginn ist die Zeit bis zum nächsten Ergebnis noch unbekannt. Die [Anzeige](src/CareReading.cs) behält die Richtungen bei. Bleibt der gewichtete Vorteil bei einer effektiven Stichprobengröße über zwei unklar, weist sie auf den Einfluss von Zeit und Auffälligkeit hin. Bei älteren Speicherständen beginnt diese Auswertung mit dem nächsten messbaren Ergebnis. Der Vergleich betrifft simulierten Stress. Stimmung und Entscheidungen bleiben unverändert.

## Ein anderes Muster an denselben Füßen

[In Pepperbergs Studie mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) kamen auch Objektpaare vor, die im Training fehlten. Wir übernahmen die Frage nach der Übertragung auf ein neues Beispiel. [Unser Vergleich](biology.de.md#erste-vorhersage-bei-einem-anderen-griff) betrifft simulierten Druck. Daraus lassen sich weder Begriffslernen noch die Physiologie eines Graupapageis ableiten.

Bei drei [synthetischen Druckverläufen](tests/GripForecastChecks.cs) stimmten alle 96 Vorhersagen je Kurve bis auf 10⁻¹⁰ überein. Wir verglichen 20 Hz, 100 Hz und eine unregelmäßige Folge mit acht Auswertungen jedes Bildes. Alle Folgen erfassten jeden Steigungswechsel. Bei unregelmäßiger Abtastung standen die interpolierten Grenzwerte 17 ms später zur Verfügung. Bis zur nächsten Grenze blieben 233 ms. Eine zwischen den Messungen verborgene Änderung kann weiterhin verloren gehen.

## In welchem Bild entsteht die Welle?

Bisher berechnete die [Darstellung](src/FeatherRenderer.cs) Wasser und Fußschatten, bevor die [Position auf dem Desktop](src/Habitat.cs) feststand. Bei einer Korrektur konnte der Schatten für ein Bild an der alten Stelle bleiben. In [36 simulierten Überschneidungen mit einem Flügel](tests/ShiftedSoleChecks.cs) waren anfangs jeweils beide Schatten sichtbar. Die Zahl der Korrekturen mit zurückgebliebenem Schatten sank von 36 auf 0. Die seitliche Verschiebung selbst bleibt bestehen.

Die [Wasseroberfläche](src/PerchFurniture.cs) erhält pro Haltung einmal die endgültige Position der Schnabelspitze aus derselben Geometrie wie der Schnabelsensor. In [drei getrennten Szenen](tests/PlacedFurnitureChecks.cs) bestimmte die erste Welle der Referenz das untersuchte Bild. Als der zweite Schnabel genau dann die Schale verfehlte, blieb das Wasser ruhig. Als der dritte wieder eintauchte, entstand sofort eine Welle. Die Höhen aller 855 Punkte pro Szene stimmten am Eingang des visuellen Systems mit der Darstellung überein. Sichtbarkeit und Erkennung folgen erst danach. Wassermenge und Entscheidungen blieben unverändert.

## Wenn die Kombination Stress vorhersagt

In einem [künstlichen Beispiel](tests/BodyProductChecks.cs) sank der Stress, wenn Durst und Müdigkeit beide hoch oder beide niedrig waren. War nur einer der Werte hoch, stieg er. Ein Sinnesreiz sagte die Richtung immer voraus. Jeder Körperwert für sich war mehrdeutig. Auch die Summe ihrer einzelnen Beiträge erfasste das Muster nicht.

Das [Körpergedächtnis](src/BodyOutcomes.cs) vergleicht den Reiz jetzt zusätzlich mit einem [Modell über alle Reize](src/BodyContext.cs). Es verwendet die sieben quadrierten Anfangswerte und alle 21 Produkte aus je zwei verschiedenen Werten. Die Koeffizienten entstehen aus Erfahrung. Beim Auftreten des Reizes hält das Modell sie fest. Es verwendet die Körperwerte zum Zeitpunkt der Entscheidung und bewertet die Vorhersage, bevor es aus dem Ergebnis lernt. Alle bisherigen Vergleiche bleiben erhalten. Die neue Prüfung kann eine Anzeige zurückhalten.

| Zusammenhang der beiden Anfangswerte mit dem Ergebnis | Vorhersagen nach bisherigen Prüfungen | Davon auch nach der neuen Prüfung |
|---|---:|---:|
| Zusammen sagen sie die Richtung immer voraus | 7.040 | 0 |
| Sie variieren unabhängig von der Richtung | 7.040 | 7.040 |
| Sie sagen die Richtung mit Wahrscheinlichkeit 0,8 voraus | 7.040 | 7.040 |

Jede Zeile umfasst 32 Folgen von je 320 Ereignissen. Gezählt wurden jeweils die letzten 220. Reize und Stressverläufe waren in allen Zeilen gleich. In der ersten Zeile lässt sich der Beitrag des Reizes vom Körpermuster nicht trennen. Die Zahlen erlauben keinen Kausalschluss.

Nach dem Vorbild von *The Alex Studies* und [der Studie zu relativen Größen](https://pubmed.ncbi.nlm.nih.gov/1935007/) prüften wir neue Beispiele getrennt. Für jede Folge der ersten Zeile verwendeten wir vier neue Kombinationen ohne weiteres Lernen. Bei den quadrierten Werten 0,41 und 0,59 statt 0,32 und 0,68 traf das lineare Modell die vorgegebene Richtung in 65 von 128 Fällen, das Modell mit Produkten in 128. Seine vorhergesagte Stärke sank von 0,18 auf etwa 0,045. Die richtige Richtung allein sagt wenig über die Größe der Änderung aus.

**Die Anpassung braucht Zeit.** In 32 weiteren Folgen lösten wir den Zusammenhang auf und stellten ihn wieder her. Nach der Rückkehr erschien die alte Vorhersage noch bis zu 80 Mal in 320 Ereignissen. In den letzten 80 Ereignissen jeder Folge blieb sie aus.

Ältere Speicherstände behalten ihre Bewertungen. Die Produktstatistik beginnt mit neuen Beobachtungen. [Die Studie zu Corticosteronmetaboliten bei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) liefert keine Kalibrierung für diesen simulierten Stresswert. Die Rechnung beeinflusst weder Stimmung noch Entscheidungen.

## Was passt zwischen die Füße?

Dieser frühere Vergleich prüfte eine mögliche Haltung an Kopien. [Heute übernimmt das Modell die Haltung im Stand](#wo-die-krallen-die-rinde-berühren), wenn beide Beine die Prüfungen bestehen.

Das Rechteck um beide Beine umfasst auch den Zwischenraum. Bei einer Korrektur auf dem eigenen Ast vergleicht die [neue Auswertung](src/LegProjection.cs) die projizierten Dreiecke jedes Beins samt Zehen und Krallen mit den damals erfassten Hindernisrechtecken. Eine gemeinsame Kante hat keine Fläche. Wenn beide Beine den Ast mit gegenüberliegenden Kontaktstellen erreichen könnten, vergleicht die Anzeige drei Lagen bei gleicher Haltung und denselben Hindernissen.

| Lage | Fälle mit mindestens einem Bein im projizierten Hindernis |
|---|---:|
| Bisheriger Versatz | 12 / 36 |
| Angezeigter Versatz | 0 / 36 |
| Füße einzeln an die Rinde angepasst, Hüften in der neuen Lage, nur berechnet | 0 / 36 |

Wir haben [dieselben 36 künstlichen Fälle](tests/ShiftedSoleChecks.cs) zweimal durchgespielt. Die Kollisionsrechnung verwendete zuerst einen vereinfachten Körper und dann die von WPF projizierten Körperteile. Beide Durchläufe ergaben die Zahlen in der Tabelle. Auch andere Körperteile können die Korrektur auslösen. Die Tabelle erfasst nur Endlagen. Bei [gesonderten Kontrollen](tests/LegProjectionChecks.cs) schnitt ein Streifen nur in der dritten Lage ein Bein. Ein Hindernis zwischen den Füßen schnitt allein das umschließende Rechteck. Die projizierten Grenzen stimmten bei drei Kamerawinkeln und drei Maßstäben mit WPF überein.

[Landestudien an Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) erfassten Fußbewegungen und Kräfte getrennt. Unser Vergleich beschreibt nur die Geometrie. Kräfte, Tiefenlage und Messwerte für Graupapageien lassen sich daraus nicht ableiten. Die Auswertung bewegt keinen Fuß und erzeugt kein Drucksignal.

## Ein Wort mit neuer Begleitung

Hilft eine visuelle Verknüpfung aus einzeln gehörten Wörtern beim ersten Auftreten eines neuen Wortpaars? [Kapitel 14 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) und [eine Studie zur gemeinsamen Aufmerksamkeit bei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/8858848/) gaben den Anstoß, den Einfluss des Kontexts auf Vorhersagen zu prüfen. Aus den Detektormeldungen lässt sich kein Wortverständnis ableiten.

[Der neue Speicher](src/SoloVision.cs) zählt vollständige Einzelwörter mit bekannter Zeitlage getrennt. Eine bestätigte Sichtung zählt einmal. Ein einzelnes Bild lässt die Klasse offen. Eine vollständig beobachtete leere Szene zählt als negatives Detektorergebnis. Bei Wortpaaren muss das Begleitwort zum ersten Mal unabhängig erfasst worden sein. Die neue Spur speichert Summen je Position ohne Wortfolge.

Bei der Dekodierung hält das Modell drei Schätzungen pro geeignetem Objekt fest. Die erste nutzt alle Einzelwörter. Die zweite nutzt das vertraute Wort und berücksichtigt den Umfang der bisherigen Daten. Die dritte gewichtet den Unterschied anhand früherer Paare mit dem vertrauten Wort an der anderen Position. Die Kombination gewichtet jede Schätzung mit der Exponentialfunktion ihrer negativen bisherigen Fehlerquadratsumme an der aktuellen Position. Erst die Auswertung verändert diese Gewichte. Eine Sichtung im Beobachtungsfenster kann der Dekodierung zeitlich vorausgehen.

[In der Simulation](tests/SoloVisionChecks.cs) bestätigte der Detektor das Objekt bei X in allen 16 Einzelbeobachtungen, bei Y in keiner von 16. Danach verwendeten wir pro Bedingung 96 neue Begleitwörter. Kleinere mittlere quadratische Fehler sind besser.

| Objekt bei Wortpaaren | Alle Einzelwörter | X allein | Andere Position | Kombination |
|---|---:|---:|---:|---:|
| Immer | 0,2500 | 0,0278 | 0,0487 | 0,0408 |
| Bei jeder Position in der Hälfte der Fälle | 0,2500 | 0,3611 | 0,2500 | 0,2556 |
| Nur bei X an erster Stelle | 0,2500 | 0,3611 | 0,4444 | 0,1586 |

Nur in der letzten Bedingung schnitt die Kombination am besten ab. Die Übertragung von der anderen Position war hier besonders irreführend. Acht weitere Fälle mit früher und später Dekodierung trennten einen fehlenden Bildstrom von einer leeren Szene. Ältere Aufzeichnungen beginnen ohne Einzelwortbelege. Die Schätzungen greifen nicht in die Wahl von Lauten oder Bewegungen ein.

## Wenn Durst auch Stress vorhersagt

**Korrektur.** Im [früheren Beispiel](tests/BodyOutcomeChecks.cs) trat der Ton immer bei hohem Anfangsdurst auf, das Gesicht bei niedrigem. Danach sank oder stieg der Stress. Beim Vergleich allein mit dem anfänglichen Stress schien der Reiz zusätzliche Information zu liefern. Der Durst sagte jedoch dieselbe Richtung voraus. Die Beobachtungen lassen beide Erklärungen zu.

Das [Körpergedächtnis](src/BodyOutcomes.cs) vergleicht den Reiz jetzt mit einer [gemeinsamen Prognose](src/BodyContext.cs) aus Hunger, Durst, Müdigkeit, Schlafdruck, sozialem Bedürfnis, Stress und Federempfindung. Das Modell lernt über alle Reize hinweg einen linearen Zusammenhang zwischen quadrierten Werten. Beim Reizbeginn hält es die Koeffizienten fest. Es verwendet die Körperwerte zum Zeitpunkt der Entscheidung und bewertet beide Vorhersagen, bevor es das Ergebnis lernt. Der neue Vergleich ergänzt die bisherigen Kontrollen. Ohne belastbaren Vorteil des Reizes zeigt die Anzeige keine Richtung an.

Wir [wiederholten dieselben Reize und Stressänderungen](tests/BodyContextChecks.cs) mit verschiedenen Ausgangswerten. Jede Zeile zählt angezeigte Stressprognosen in 64 simulierten Folgen. Nach den ersten 100 Ereignissen werteten wir jeweils 220 weitere aus. Die Spalten unterscheiden sich nur in den geforderten Vergleichen.

| Information zu Beginn | Bisherige Kontrollen | Mit gemeinsamem Vergleich |
|---|---:|---:|
| Durst und Müdigkeit verraten jeweils die Richtung | 14.080 | 0 |
| Ihre quadrierten Werte verraten sie gemeinsam | 14.080 | 0 |
| Beide variieren unabhängig von der Richtung | 14.080 | 14.080 |

In der letzten Zeile stimmte jede angezeigte Richtung. Im Versuchsaufbau sagte der Reiz den Verlauf perfekt voraus. Die Zahlen prüfen, wie die Anzeige konkurrierende Erklärungen trennt. Daraus lässt sich keine emotionale Fähigkeit eines Papageis ableiten.

**Was geschieht, wenn sich der Zusammenhang ändert?** In 64 weiteren Folgen lösten wir die Verbindung zwischen Ausgangswerten und Reiz und stellten sie dann wieder her. In den letzten 80 Beobachtungen jeder mittleren Phase erschienen alle 5.120 Prognosen. Im entsprechenden Abschnitt der letzten Phase erschien keine. Die Umstellung brauchte Zeit. In einer Folge ließ das Modell nach Wiederherstellung des Zusammenhangs noch 86 Anzeigen innerhalb von 320 Ereignissen zu.

Ältere Aufzeichnungen behalten ihre bisherigen Werte. Der neue Vergleich lernt nur aus späteren Beobachtungen. Stimmung, Entscheidungen und Bewegung bleiben unverändert. Die [Studie über Corticosteron-Metaboliten bei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/27672512/) liefert keine Kalibrierung für diesen simulierten Stresswert.

## Eine durchgehende Kralle

Bisher lief die Kralle schon in der Mitte spitz zu und wurde dann wieder breiter. [Beide Teile](src/Plumage.cs) teilen sich jetzt am Knick einen Ring. Der Desktop, der visuelle Eingang und die gemeinsame 3D-Szene verwenden dasselbe Profil. Zehenbahnen und Druckberechnung blieben unverändert.

Wir prüften jeden Fuß an [119 Stellen des eigenen Astes](tests/ClawProfileChecks.cs) mit jeweils drei Griffstärken. Jede Zeile zählt Stellungen eines Fußes, in denen mindestens eine der vier Krallen das Kriterium erfüllte.

| 714 statische Stellungen | [Bisheriges Profil](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/a35d2ffba5e9d299a57eccac906033bd54d55f26/jako-juli/jako) | Durchgehendes Profil |
|---|---:|---:|
| Ein Dreieck der Kralle durchstößt die gezeichnete Rinde | 209 | 0 |
| Ein Eckpunkt der Kralle liegt innerhalb der berechneten Oberfläche | 225 | 0 |

Weitere 130 Stichproben erfassen das Öffnen und Schließen der Zehen an geneigten Ästen. Die Gelenkzentren und die Ränder der Naht stimmen bis auf weniger als 10⁻¹² Modelleinheiten überein. Kontakte in derselben Ebene und die Zeit zwischen den Stichproben sind damit nicht abgedeckt.

**Die seitliche Verschiebung bleibt offen.** Bei [239 verschobenen Haltungen mit ausreichender Reichweite beider Beine](tests/BarkReachChecks.cs) lag in 214 Fällen noch ein Krallenpunkt im Holz. Erst als wir Kopien beider Füße einzeln an die Rinde anpassten, sank die Zahl auf null. Diese Rechnung versetzt Jako nicht.

[Landungen von Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) gaben den Anstoß, Zehen und Krallen beim Kontakt zu untersuchen. Die Form beruht auf Modellannahmen. Uns fehlen entsprechende Messungen an Graupapageien.

## Reichen beide Beine bis zum Ast?

Die folgenden Ergebnisse beziehen sich auf das [frühere Krallenprofil](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/a35d2ffba5e9d299a57eccac906033bd54d55f26/jako-juli/jako).

Zehen können auf beiden Seiten des Astes liegen, obwohl das Bein dafür zu kurz wäre. Die [neue Reichweitenberechnung](src/BarkReach.cs) hält die dargestellten Hüften und die seitliche Position beider Füße fest. Sie berechnet die Zehen an Kopien der Füße mit Höhe, Tiefe und Radius der örtlichen Rinde neu. Erst wenn beide Beinsegmente ihre Länge behalten, prüft sie möglichen Druck an gegenüberliegenden Zehen. Die Anzeige trennt die Schätzung von der dargestellten Haltung. Bei fehlender Messung erhält das sensorische Netz keinen neuen Kontaktbeleg.

Bei allen [36 bisherigen simulierten Korrekturen](tests/ShiftedSoleChecks.cs) konnten in dieser Rechnung beide Beine den Ast erreichen. Der frühere Wert von 5 aus 36 beschreibt die tatsächlich gezeichnete Haltung. Jakos Haltung blieb unverändert.

Angeregt durch *The Alex Studies* und die [Arbeit von Pepperberg und Brezinsky mit neuen Beispielen](https://pubmed.ncbi.nlm.nih.gov/1935007/) werteten wir die [nächsten 250 Geometrien](tests/BarkReachChecks.cs) getrennt aus. Sie umfassen fünf Ausgangspositionen, fünf andere Kameraneigungen und fünf neue Verschiebungen in beide Richtungen. **In 239 Fällen reichten beide Beine bis zum Ast, in 11 nur eines.** Der Versuch prüft eine geometrische Bedingung. Er erlaubt keine Aussage über die Intelligenz des Vogels.

In den 239 Fällen mit beidseitiger Reichweite untersuchten wir die Eckpunkte der beiden starren Krallenteile jeder Zehe. Die größte Eindringtiefe sank in 238 Fällen. Das Maximum im gesamten Feld fiel von 0,09734 auf 0,00232 Modelleinheiten. In allen 239 Fällen blieb eine Überschneidung. In fünf Fällen schlossen wir Punkte jenseits der Schnittfläche aus. Die Rechnung prüft die analytische Rindenoberfläche und kann keine kollisionsfreie Bewegung zwischen den Haltungen nachweisen.

[Sperlingspapageien der Art *Forpus coelestis* setzen Zehenballen und Krallen beim Greifen unterschiedlich ein](https://pubmed.ncbi.nlm.nih.gov/31385573/). Deshalb prüfen wir beides getrennt. Segmentlängen und Druckschätzungen stammen aus Jakos Modell. Vergleichbare Messwerte vom Graupapagei liegen uns nicht vor.

## Wo die Füße den Ast berühren

Eine seitliche Korrektur kann den ganzen Vogel auf dem Bildschirm entlang des Astes versetzen. Das Holz krümmt sich auch in der Tiefe. In einer simulierten Begegnung verschob sich der Vogel bei 21° Kameraneigung um 62 Pixel nach links. Bei gleicher Zehenhaltung sank die Zahl der oberflächennahen Punkte von 24 auf fünf. Vier weitere Punkte lagen tief im Holz.

Die [neue Messung](src/ShiftedSoles.cs) vergleicht dieselbe Haltung an zwei Positionen auf dem eigenen Ast. Sie prüft die auf Pixel gerundete Verschiebung anhand der tatsächlich gezeichneten 3D-Position. An jedem Fuß erfassen wir drei Abschnitte pro Zehe. Wir vergleichen den radialen Abstand jedes Mittelpunkts zur Rinde mit dem Radius des Abschnitts. Mehr als einen Radius im Holz gilt als tief. Wir zählen auch Füße mit oberflächennahen Punkten auf beiden Seiten des Astes. Die Anzeige trennt diese Schätzung von der Druckmessung. Fehlende Druckwerte bleiben unbekannt.

Die [36 WPF-Fälle](tests/ShiftedSoleChecks.cs) kombinieren zwei Richtungen, zwei Bildschirmmaßstäbe, Kameraneigungen von 13°, 21° und 29° sowie drei Flügelpositionen. Die synthetische Flügelgrenze überlappte den Körper in zwei aufeinanderfolgenden Meldungen. Haltung und gekrümmter Ast stammen aus der Darstellung. Zwei weitere Rechnungen veränderten nur die Tiefe entlang der Blickrichtung bei unveränderten Bildschirmkoordinaten.

| Position | Oberflächennah von 864 | Tief im Holz | Beide Füße mit beidseitigem Kontakt von 36 |
|---|---:|---:|---:|
| Darstellung nach der Korrektur | 236 | 185 | 5 |
| Gemeinsame Tiefe beider Füße | 590 | 5 | 34 |
| Eigene Tiefe für jeden Fuß | 621 | 0 | 31 |

Die letzten beiden Zeilen existieren nur im Test. Bei gemeinsamer Tiefe fehlte zweimal der beidseitige Kontakt bei doppeltem Maßstab. Getrennte Tiefen beseitigten alle tiefen Punkte, doch in fünf Fällen fehlte der beidseitige Kontakt. Beide Rechnungen lassen Beinreichweite, Kräfte und die vollständige Oberfläche offen. Das Ergebnis zeigt eine mögliche Ursache für sichtbares Rutschen im Stand. Es erklärt keinen bestimmten Flug.

[Sperlingspapageien der Art *Forpus coelestis* passten die Bewegung von Zehen und Krallen beim Kontakt an die Oberfläche an](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/). Diese Vergleichsstudie motiviert die Prüfung der Kontaktstellen. Die 24 Punkte und geometrischen Kriterien sind Modellannahmen. Entsprechende Messwerte vom Graupapagei liegen uns nicht vor.

## Was erklärte der Ausgangswert bereits?

**Korrektur zum ersten Versuch.** Hoher Durst nahm immer ab, geringer Durst immer zu. In einer Bedingung sagte der Reiz die Richtung aller 14.080 Änderungen richtig voraus. Das gelang auch allein mit dem Ausgangswert. Der Versuch konnte den zusätzlichen Beitrag des Reizes daher nicht belegen.

Das [Körpergedächtnis](src/BodyOutcomes.cs) berechnet für jedes der sieben Bedürfnisse eine eigene Gerade über alle Reize hinweg. Aus dem quadrierten Anfangswert schätzt es den quadrierten Endwert. Bei konstanten Eingaben nutzt es den mittleren Endwert. Koeffizienten und Reizprognose stehen bei Reizbeginn fest. Der Vergleich nutzt den Ausgangswert zum Zeitpunkt der Wahl. Erst nach der Bewertung beider Prognosen am selben späteren Ergebnis lernen beide Modelle daraus. Die Anzeige verlangt auch gegenüber dieser zusätzlichen Schätzung einen verlässlichen Rückgang des quadratischen Fehlers. Alte Aufzeichnungen behalten ihre Reizspuren und beginnen ohne Vergleichswerte.

In den [synthetischen Reihen](tests/BodyOutcomeChecks.cs) blieben Reizfolge und Änderungen der quadrierten Werte gleich. Jede Zelle umfasst 64 Reihen mit je 220 bewerteten Ereignissen nach 100 anfänglichen Beobachtungen. Die Zahlen geben die anzeigefähigen Durstprognosen an, in Klammern die mit richtiger Richtung.

| Ausgangswerte | Eindeutiger Reiz | 80 % Zuordnung | Zufälliges Ergebnis | Gemeinsamer Trend |
|---|---:|---:|---:|---:|
| Verraten die Richtung | 0 | 0 | 0 | 0 |
| Konstant | 14.080 (14.080) | 1.970 (1.588) | 4 (2) | 9 (8) |
| Unabhängig wechselnd | 14.080 (14.080) | 1.945 (1.565) | 4 (2) | 9 (8) |

Die beiden rechten Kontrollen erzeugen noch vereinzelt irreführende Anzeigen. Ein linearer Vergleich kann nicht alle Störfaktoren ausschließen.

Angeregt durch *The Alex Studies* und die [Studie von Pepperberg und Brezinsky zur relativen Größe](https://pubmed.ncbi.nlm.nih.gov/1935007/) trennten wir Erstkontakte vom weiteren Lernen. Bei zwei neuen Ausgangswerten lag die bisherige Reizprognose für den Durst in zwei von vier Kombinationen falsch. Der Vergleich für ein einzelnes Bedürfnis hielt alle vier Durstprognosen zurück und ließ die Stressprognose stehen. Der [gemeinsame Vergleich](#wenn-durst-auch-stress-vorhersagt) hält auch die Stressprognose zurück. Der synthetische Versuch prüft die Zuordnung der Signale. In 128 gepaarten Entscheidungen blieben Handlung und Zustand des Zufallsgenerators gleich.

## Zwei Bedürfnisse zugleich

Der Durst kann nachlassen, während die Müdigkeit zunimmt. In einer Summe können sich beide Änderungen aufheben. Das [Körpergedächtnis](src/BodyOutcomes.cs) erfasst Zu- und Abnahmen getrennt für Hunger, Durst, Müdigkeit, Schlafdruck, soziales Bedürfnis, Stress und Federempfindung. Frühere Einträge bleiben erhalten. Die neuen Spuren entstehen erst aus späteren Beobachtungen.

Die Vorhersage steht beim Einsetzen des Reizes fest. Für das Lernen braucht das Modell gültige Körperwerte vor und nach seiner eigenen Wahl. Wiederholte Bilder zählen nur einmal. Die Anzeige prüft, ob die Richtung bei denselben späteren Ereignissen sowohl den unveränderten Zustand als auch die gemeinsame Prognose der anderen Reize übertrifft. Auch die Streuung der Messwerte zählt. Der neue Pfad gibt keine Bewegungsbefehle.

Der [erste Versuch](tests/BodyOutcomeChecks.cs) bildete die gegenläufigen Änderungen ab. Auch die Ausgangswerte verrieten die Richtung. Der Vergleich oben trennt diese Effekte.

[Costa et al. (2016)](https://pubmed.ncbi.nlm.nih.gov/27672512/) fanden bei Graupapageien einen Zusammenhang zwischen federschädigendem Verhalten und Corticosteronmetaboliten. Die simulierte Federempfindung erfasst dieses Verhalten nicht. Der Stresswert ist hormonell unkalibriert. Die sieben Kanäle und die Vertrauenskriterien sind Modellannahmen.

## Ortswechsel ohne Schritt

Das [Griffgedächtnis](src/GripContinuity.cs) erfasst die Druckverteilung an 24 Kontaktpunkten, solange beide Füße auf derselben Unterlage lasten. An jedem Fuß müssen gegenüberliegende Zehen Druck melden. Das bisherige Muster liefert eine Vorhersage für die nächste Messung. Die Anpassung hängt von der verstrichenen Zeit ab. Eine Bildwiederholung hat kein zusätzliches Gewicht. Die Zeitkonstante von 250 ms ist eine technische Annahme.

Bei einer Positionskorrektur vergleicht die Anzeige den letzten gültigen Messwert vor der Lücke mit dem ersten gültigen Wert danach. Sie [wertet die früheren Vorhersagen getrennt aus](biology.de.md#wenn-die-füße-vom-gedächtnis-abweichen). Auf jeder Seite sind maximal 125 ms Abstand zulässig. Der Kontakt in der Lücke bleibt unbekannt. Der Vergleich gilt für diese Sitzung und hat keinen Einfluss auf Zielwahl, Schritte oder Flug.

[Druckprüfung](tests/GripContinuityChecks.cs) · [Napf- und Flügelgrenzen](tests/NamedContactChecks.cs)

## Zwei Messungen, eine Landung

Ein rascher Griff des ersten Fußes und wenig Last auf dem zweiten Fuß können auf unterschiedliche Zeiten hindeuten. [GripCoordination](src/GripCoordination.cs) vergleicht Vorhersagen aus beiden Signalen mit Schätzungen aus jedem einzelnen. Alle beruhen auf denselben bestätigten Kontakten. Erst ein stabiler Griff erlaubt die Auswertung. Ändern sich die Signale immer gemeinsam, lassen sich die Einflüsse nicht trennen. Dann bleibt die gemeinsame Schätzung ungenutzt.

Im [kontrollierten Versuch](tests/GripCoordinationChecks.cs) hing die Zeit absichtlich von beiden Signalen ab. Nach 64 Beispielen lag der mittlere absolute Fehler bei vier neuen Kombinationen bei **0,453 ms**. Die bisherige Schätzung lag bei **14,300 ms**. In 32 Durchgängen mit je 384 unabhängigen Zufallsbeispielen gewann das gemeinsame Modell nie ausreichend Vertrauen. Diese Versuche prüfen das Schätzverfahren. Ob die Landungen im laufenden Betrieb besser werden, bleibt offen. Das Beobachtungsfenster nennt die verwendeten Signale. Die Schätzung steuert weder Bewegung noch Zielwahl.

## Verrät der Druck, wann der zweite Fuß greift?

Wenn die Zehen des ersten Fußes zu 65 % geschlossen sind, wie viel Last trägt dann schon der andere Fuß? [GripLoadTiming](src/GripLoadTiming.cs) schätzt die verbleibende Zeit bis zum beidseitigen Griff auf zwei Wegen. Der erste nutzt nur den zeitlichen Verlauf, der zweite den Druckanteil des nachfolgenden Fußes. Beide Schätzungen entstehen vor dem Ergebnis. Erst ein stabiler Griff erlaubt den Vergleich. Kehrt sich der Zusammenhang um, verliert der bisherige Vorsprung seine Gültigkeit.

Im [kontrollierten Versuch](tests/GripLoadTimingChecks.cs) haben wir bei gleicher Anfangsbewegung die Dauer gezielt vom Druck abhängig gemacht. Nach 48 Beispielen sank der mittlere absolute Fehler bei **zwei neuen Druckstufen** von 18,857 ms auf 0,600 ms. Beide Versuche starteten mit demselben Speicherstand. Das misst die Interpolation in diesem konstruierten Fall. Ob der Druck im Alltag hilft, ist offen. Die Schätzung erscheint im Beobachtungsfenster und kann weder Füße bewegen noch ein Ziel wählen.

## Wann tragen beide Füße Gewicht?

Die [Fußsensoren](src/PerchContact.cs) erfassen zwölf Druckpunkte pro Fuß. Nachdem beide Füße den Ast verlassen haben, misst das [Zeitgedächtnis](src/GripInterval.cs), wie lange sich die Zehen des zuerst aufsetzenden Fußes von 25 auf 65 Prozent schließen. Dann schätzt es die Zeit, bis **beide** Füße zu mindestens 90 Prozent geschlossen sind und die Zehen auf gegenüberliegenden Seiten des Astes Druck ausüben. Der Druck muss weitere 50 ms anhalten. Die Schwellen gehören zur Simulation. Sie wurden an keinem lebenden Vogel überprüft.

Nach vier vollständigen Beispielen steht die mittlere Dauer zur Verfügung. Eine zweite Schätzung berücksichtigt zusätzlich die aktuelle Schließgeschwindigkeit. Beide werden vor dem Ergebnis festgehalten. Die zweite kommt erst zum Einsatz, wenn sie den absoluten Fehler bei späteren Landungen zuverlässig senkt. In den [Sensortests](tests/GripIntervalChecks.cs) verschwand der Vorteil, als sich der Zusammenhang umkehrte. Acht Auswertungen desselben Bildes ergaben identische Speicherwerte. Der Befund erscheint in der Fußanzeige. Zielwahl, Flugbahn und Griffsteuerung bleiben davon unabhängig.

Bei sechs [gerenderten Rückflügen](tests/ChangingClearanceChecks.cs) in zwei Richtungen und mit drei Bildraten betrug das Intervall 112–119 ms. Die sechs blockierten Kontrollflüge lieferten keine Beispiele. Aus Positionsmeldungen allein lässt sich weder der Druck noch der genaue Verlauf zwischen zwei Meldungen ablesen.

## Freiraum nach dem Abflug

Bei einem Flug über den eigenen Ast oder beim Rückflug konnte ein anderer Körper in die Flugbahn geraten, während die Berechnung noch vom Platz beim Start ausging. Im [WPF-Vergleich](tests/ChangingClearanceChecks.cs) bleiben Ziel, Hindernis und Zeitverlauf gleich. Nach 0,60 s steigt die Oberkante um 88 Pixel. **A** behält den ersten Bogen bei und stößt nach 1,16 s an. **B** misst den Freiraum neu. Nach 2,60 s erreichen die Füße den Zielpunkt. Die Grafik zeigt den Bildschirmabstand zwischen dem Bezugspunkt der Füße und der gewählten Griffstelle. Der Zehendruck wird getrennt gemessen.

![A bleibt 420 Pixel vor dem Ziel hängen. B erreicht den Punkt nach 2,60 Sekunden.](crossing-clearance.svg)

In beiden Richtungen bei 17, 25 und 60 Bildern pro Sekunde ergaben sich sechs blockierte Kontrollflüge und sechs Ankünfte mit der Aktualisierung. Die [Berechnung](src/CrossingClearance.cs) verteilt die fehlende Höhe auf die verbleibende horizontale Strecke. Horizontaler Verlauf, Griffziel und Flügelphase bleiben erhalten. Die Korrektur muss unter die Decke passen und in der verbleibenden Zeit erreichbar sein. Die Kontaktprüfung für Körper und Gliedmaßen bleibt aktiv.

Eine weitere Reihe variiert Richtung, Flugart, Höhe, seitlichen Versatz und Meldezeitpunkt. Jede Zeile umfasst 120 künstliche Fälle. In der letzten Spalte greift weiterhin die bisherige Kontaktberechnung. Hier kann der Flug noch stocken.

| Vergangene Flugzeit | Bereits frei | Nach Korrektur frei | Kontaktberechnung |
|---:|---:|---:|---:|
| 12 % | 28 | 68 | 24 |
| 20 % | 28 | 52 | 40 |
| 26 % | 28 | 44 | 48 |
| 30 % | 28 | 40 | 52 |
| 34 % | 36 | 28 | 56 |

Jede akzeptierte Kurve wurde erneut in 2.000 Intervallen geprüft. Das [Zeitgedächtnis](src/TravelLearning.cs) lernt bei einem ohne Blockade abgeschlossenen Flug einmal aus dem gemessenen Restweg ab der ersten Korrektur. Wiederholte Meldungen zählen nicht als weitere Flüge. Die Schätzung bleibt von gewöhnlichen Flugzeiten getrennt und wählt kein Ziel. Nach der [Installation der Modelle](README.de.md) lässt sich der Versuch unter Windows mit `./build.ps1 -Test` wiederholen.

Für eine eigene Zeitmessung spielten wir die gemessene Rückkehr nach rechts 64-mal in zwei Geschwindigkeiten ab. Dann hielten wir das Lernen an und prüften zwei neue Geschwindigkeiten auf derselben Bahn. Ab dem letzten Bild vor der Korrektur betrugen die vorhergesagten Zeiten bis zur Ausrichtung der Füße 1,913 und 2,147 Sekunden. Die ersten passenden Bilder kamen nach 1,918 und 2,152 Sekunden. Einmaliges und achtmaliges Lesen jedes Bildes ergab identische gespeicherte Werte und Vorhersagen. Die Übertragung auf eine andere Geometrie bleibt offen.

## Wenn derselbe Druck zurückkehrt

Das Zeitfenster endet 32 ms nach dem ersten Impuls der Schaltzelle für Druckanstieg. Bei Dateneingang erhält eine Kopie des Fußes bis zu dieser Frist keinen weiteren Druck. Das Gewebe entspannt sich, Membranen setzen sich zurück und Signale unterwegs treffen ein. Jeder Fuß lernt das Gewicht dieser Schätzung aus abgeschlossenen Beobachtungen. Er unterscheidet Punktmessungen von Intervallmitteln und vorhandenen von fehlendem Druck bei Dateneingang. Bei Unterbrechung verfällt die offene Prognose. Die Kopie kann den Fuß nicht bewegen.

In einer separaten Prüfversion das Skript für [Äste](tests/Measure-SupportEdge.ps1) oder [Punktmessungen](tests/Measure-PressurePoints.ps1) mit `-ChecksFolder <Build> -ReleaseEstimate` ausführen. Für weitere Intervalle `-AdditionalRates` ergänzen. Für den [Vergleich beim Aufsetzen](#erster-kontakt-nach-einem-tempowechsel) im Astskript neben dem Pfad nur `-ReleaseTransfer` verwenden. Die Tabelle zeigt mittlere quadratische Fehler für Zeilen mit `CostExamples > 0`.

| Eingang | Prognosen | Bisher | Keine weitere Last | Gleiche Anteile | Gelernter Anteil |
|---|---:|---:|---:|---:|---:|
| Bewegter Ast | 14634 | 3,897 | 1,380 | 1,498 | 0,982 |
| Sechs Messfolgen | 2700 | 95,914 | 97,063 | 83,381 | 81,072 |
| Drei weitere Intervalle | 917 | 100,820 | 91,664 | 80,662 | 78,401 |
| Zeit und Tempo geändert, sofortige Übermittlung | 196 | 5,775 | 0,000 | 1,444 | 0,421 |

Beim bewegten Ast sank der Fehler gegenüber der bisherigen Prognose in 9127 Fällen und stieg in 199. In allen 11.382 Fällen ohne Druck bei Dateneingang blieb die Last aus. Ein fehlerfreies Ergebnis für diese Gruppe sagt wenig über die Rückkehr des Drucks aus.

Wie in *The Alex Studies* und [Pepperbergs Untersuchung mit neuen Beispielen für Alex](https://pubmed.ncbi.nlm.nih.gov/1935007/) trennten wir die erste Prognose von späterer Anpassung. Den [Rückkehrvergleich](tests/Measure-PressureReturn.ps1) mit `-ChecksFolder <Build>` ausführen. Jede Folge beginnt mit denselben 24 Kontakten. Danach beträgt die erste Prognose in allen vier Fällen 0,053. In den ersten 16 Durchläufen bleibt die zweite Last aus oder setzt 4,375 ms nach der Prognose mit 0,18, 0,27 oder 0,36 m/s ein. Die beobachteten Kosten sind 0, 9,5, 19 und 28,5.

[In den Durchläufen 17 bis 24](biology.de.md#nach-dem-ende-des-drucks) betragen die Restkosten jeweils null. Bei der schnellsten Folge fällt die Prognose von 20,77 auf 15,76. Das Gewicht der Schätzung ohne weitere Last bleibt in diesen acht Durchläufen bei null. Diese langsame Anpassung zeigt eine Grenze des Modells. Die Messfolgen erlauben keine Aussage zum Begriffslernen eines Vogels.

## Erster Kontakt nach einem Tempowechsel

Die [Kostenschätzung](src/HeatWaterBalance.cs) verbindet jetzt die [weiter unten](#wann-hilft-eine-engere-grenze) beschriebenen Korrekturen. Jeder Fuß lernt getrennte Gewichte für Punktmessungen und Intervallmittel, für vorhandenen oder fehlenden Druck beim ersten Impuls und dafür, ob ein weiteres Ereignis schon feststeht. Der Anteil beginnt bei der Hälfte. Nur abgeschlossene Prognosen mit unterschiedlichen Alternativen ändern ihn nach der Bewertung. Bei Unterbrechung verfällt die offene Prognose.

In einer separaten Prüfversion das Skript für [Äste](tests/Measure-SupportEdge.ps1) oder [Punktmessungen](tests/Measure-PressurePoints.ps1) mit `-ChecksFolder <Build> -LearnedCost` ausführen. Die integrierten Prognosen stimmten in allen 18.251 bewerteten Fällen bis auf 10⁻⁹ mit dem [bisherigen Vergleich](tests/Compare-SignalBounds.ps1) überein. Für die 14.634 Astprognosen sank der mittlere quadratische Fehler von 4,198 mit der Untergrenze allein auf 3,897. Diese Folgen waren bei der Wahl der Gruppierung bekannt.

Wie in *The Alex Studies* und [Pepperbergs Untersuchung mit neuen Beispielen für Alex](https://pubmed.ncbi.nlm.nih.gov/1935007/) bewerteten wir veränderte Eingaben beim ersten Auftreten. Im Astskript beginnen mit `-EntryTransfer` alle Fälle mit denselben 24 Kontakten. Bei 23 davon setzte eine Prognose ein. Eine zusätzliche Beschleunigung von ±400 Pixel/s² kehrt nach 3 ms ihre Richtung um. Das Modell erhält weder das Vorzeichen noch das Ergebnis vorab. Der Vergleich prüft eine numerische Prognose und erlaubt keine Aussage zum Begriffslernen.

| Erster Kontakt | Prognosen | Nur Untergrenze | Einzelbeiträge | Gelernter Anteil |
|---|---:|---:|---:|---:|
| Unverändert | 98 | 7,287 | 7,657 | 7,304 |
| Nur Zeitpunkt | 196 | 5,883 | 6,660 | 5,925 |
| Nur Tempo | 196 | 7,141 | 7,478 | 7,154 |
| Beides | 196 | 5,735 | 6,480 | 5,775 |

Die Tabelle zeigt mittlere quadratische Fehler bei sofortiger Übermittlung. In 28 der 714 Fälle blieb der Impuls der Schaltzelle für Druckanstieg aus. Als dieselben Daten bei 21 ms und danach alle 32 ms in Paketen eintrafen, lagen die Restkosten in allen 686 bewerteten Fällen bei null. Eine gemeinsame Auswertung würde den Fehler halbieren. Die Untergrenze allein schnitt in jeder Tabellenzeile am besten ab.

Für [Fall 89](biology.de.md#eine-millisekunde-später) den [Phasenvergleich](tests/Measure-EntryPhase.ps1) mit `-ChecksFolder <Build> -Steps 256` starten. Wir verschoben beide Kontakte gemeinsam innerhalb eines Intervalls von 1 ms. Die Kosten über 96 ms wichen allein durch die Zeitänderung bei 9 Versätzen ab, allein durch das Tempo bei 22 und durch beides bei 19. Es sind wiederholte Messungen derselben Geometrie.

## Wann hilft eine engere Grenze?

Für einen getrennten Prüflauf das Skript für [Äste](tests/Measure-SupportEdge.ps1) oder [einzelne Druckmessungen](tests/Measure-PressurePoints.ps1) mit `-ChecksFolder <Build> -BoundedCost` ausführen. Die Frist endet 32 ms nach dem ersten Impuls der Schaltzelle im Kanal für Druckanstieg. Ein im nächsten Schritt ausgesandtes Signal kostet eine Einheit. Nur wenn der vierte Schritt in die Frist fällt, kommen zwei Einheiten für die Ankunft und eine halbe je Impuls der Schaltzellen in diesem Schritt hinzu. Bereits unterwegs befindliche Signale und frühere Impulse werden jeweils einmal berücksichtigt.

Die Tabelle zeigt den mittleren quadratischen Fehler in quadrierten Signaleinheiten für Zeilen mit `CostExamples > 0`. Die erste Korrektur hebt `WithRelays` mindestens auf `MinimumCost` an. `WithBounds` begrenzt die erwartete Zahl der Aussendungen und die Impulse im vierten Schritt einzeln. Die Gewichte früherer Beobachtungen und die Schätzung der späteren Beiträge bleiben erhalten. [Kontakt 801](biology.de.md#drei-signale-und-zwei-spätere-impulse) zeigt, wie eine zu hohe Erwartung für den Rest die Summe verzerrt.

| Eingang | Prognosen | Bisher | Nur Untergrenze | Einzelbeiträge | Im Test gelernt |
|---|---:|---:|---:|---:|---:|
| Ast · 0,375 ms | 7308 | 8,051 | 6,808 | 6,350 | 6,358 |
| Ast · 0,875 ms | 7326 | 2,256 | 1,594 | 2,100 | 1,443 |
| 1 ms | 318 | 97,993 | 97,437 | 103,502 | 95,709 |
| 4 ms | 315 | 108,938 | 108,594 | 111,556 | 107,945 |
| 8 ms | 311 | 102,560 | 100,704 | 100,032 | 100,519 |
| 16 ms | 271 | 93,348 | 91,881 | 86,982 | 87,797 |
| Zwischen Kontakten | 1221 | 98,338 | 97,340 | 98,503 | 95,955 |
| Während des Kontakts | 264 | 96,859 | 91,640 | 84,088 | 84,525 |
| Zusätzlich · 2 ms | 317 | 101,783 | 101,512 | 108,568 | 102,233 |
| Zusätzlich · 6 ms | 311 | 116,326 | 114,664 | 106,496 | 107,627 |
| Zusätzlich · 12 ms | 289 | 104,189 | 97,097 | 90,508 | 91,943 |

Beim bewegten Ast unterschritten 583 bisherige Prognosen die Untergrenze. Beide Korrekturen schließen das rechnerisch aus. Über alle Astfolgen sank der Fehler von 5,150 auf 4,198 mit der Untergrenze allein und auf 4,222 mit einzeln korrigierten Beiträgen. Letztere halfen in 14 von 18 Folgen. Alle drei aufsteigend geordneten Folgen bei 0,875 ms Versatz verschlechterten sich.

Für den [getrennten Vergleich](tests/Compare-SignalBounds.ps1) genügt bei Ästen `-ChecksFolder <Build>`. Für die sechs Messfolgen kommt `-Points` hinzu, für die letzten drei Zeilen `-AdditionalRates`. Das Skript gewichtet die Korrekturen anfangs gleich und lernt aus [früheren Fehlern](src/ForecastCalibration.cs) mit einer Skala von drei Einheiten. Die Gewichte beginnen mit jeder Folge neu. Sie hängen davon ab, ob beim ersten Impuls Druck anlag und ob mindestens eine der beiden neuen Untergrenzen positiv ist. Die Bewertung geht dem Lernen voraus.

Wir wählten diese Gruppierung nach einem Vergleich von vier Varianten an den ersten acht Zeilen. Bei den zusätzlichen Intervallen verbesserte die Mischung die bisherige Prognose bei 6 und 12 ms und verschlechterte sie bei 2 ms. Wie in *The Alex Studies* und [Pepperbergs Untersuchung relativer Größe mit Alex](https://pubmed.ncbi.nlm.nih.gov/1935007/) weisen wir veränderte Bedingungen getrennt aus. Die Messfolgen verwenden dieselben Druckverläufe erneut. Sie prüfen die Empfindlichkeit gegenüber dem Messzeitpunkt und erlauben keine Aussage über das Begriffslernen eines Vogels.

## Welche Kosten standen beim Dateneingang schon fest?

[Die Rechnung](src/HeatWaterBalance.cs) endet 32 ms nach dem ersten Impuls für steigenden Druck. Die bereits unterwegs befindlichen Signale und der Zustand der Relaiszellen bestimmen die Ankünfte und Relaisimpulse der nächsten drei Schritte. Bleibt weniger Zeit, zählt nur der Rest. Neue Impulse können währenddessen weitere Energie kosten. Wir ersetzen ausschließlich den erwarteten Beitrag der Relaisimpulse in diesem kurzen Abschnitt und verwenden die Gewichte der ursprünglichen Schätzung.

Für [Einzelmessungen](tests/Measure-PressurePoints.ps1) und [bewegte Äste](tests/Measure-SupportEdge.ps1) gibt es die Option `-RelayCost`. Die Tabelle zeigt mittlere quadratische Fehler in quadrierten Signalkosteneinheiten für Fälle mit `CostExamples > 0`. Die mittlere Fehlerspalte nimmt den größeren Wert aus der bisherigen Schätzung und `FixedCost`. Die letzte Spalte ersetzt den erwarteten Relaisanteil durch den berechneten Wert. Der Vergleich umfasst auch Impulsfolgen, bei deren Eingang keine Zehe mehr belastet war.

| Eingabe | Bewertet | Bisher | Mit Untergrenze | Relaisanteil ersetzt |
|---|---:|---:|---:|---:|
| 1 ms | 318 | 97,900 | 97,900 | 97,993 |
| 4 ms | 315 | 110,167 | 110,139 | 108,938 |
| 8 ms | 311 | 103,787 | 103,787 | 102,560 |
| 16 ms | 271 | 95,005 | 95,000 | 93,348 |
| Wechsel zwischen Kontakten | 1221 | 99,282 | 99,277 | 98,338 |
| Wechsel im Kontakt | 264 | 98,726 | 98,723 | 96,859 |
| Ast, 0,375 ms Versatz | 7308 | 8,246 | 8,244 | 8,051 |
| Ast, 0,875 ms Versatz | 7326 | 2,301 | 2,299 | 2,256 |

Bei 940 von 2127 Vorhersagen am Ast mit feststehendem Relaisimpuls traf in diesen Schritten kein Signal ein. Bei [Kontakt 827](biology.de.md#ein-impuls-nach-dem-kontakt) betrug die bisherige Schätzung 0,298, die Untergrenze 0,500 und die neue Schätzung 0,721. Die gemessenen Kosten lagen bei 0,500. Auch bei besserem Mittelwert kann der Fehler im Einzelfall steigen.

Eine unabhängige Rechnung prüfte 3456 synthetische Kontakte und 15.066 Fälle am Ast. [Pepperberg variierte bei Alex die Beispiele für relative Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/). Nach dem Vorbild von *The Alex Studies* weisen wir Ergebnisse bei veränderten Messbedingungen separat aus. Die Reihen verwenden dieselben Bewegungen mehrfach und erlauben keine Zählung als unabhängige Tierbeobachtungen.

## Hilft der erwartete Druck bei der Kostenschätzung?

Die Vergleiche für [Einzelmessungen](tests/Measure-PressurePoints.ps1) und [Kontakte am bewegten Ast](tests/Measure-SupportEdge.ps1) laufen mit `-PressureCost`. Jede Zeile vergleicht mittlere quadratische Fehler für **dieselben Vorhersagen** in quadrierten Signalkosteneinheiten. Die zeitliche Schätzung berücksichtigt den Druckbeginn. Die zweite Schätzung korrigiert die mittlere Abweichung. Die dritte berücksichtigt zusätzlich den erwarteten Anteil weiterhin belasteter Zehen.

| Eingabe | Bewertet | Zeitverlauf | Korrektur der Abweichung | Mit Druck |
|---|---:|---:|---:|---:|
| 1 ms | 217 | 139,302 | 142,804 | 118,185 |
| 4 ms | 193 | 159,098 | 157,558 | 91,393 |
| 8 ms | 158 | 168,167 | 151,779 | 103,802 |
| 16 ms | 120 | 168,936 | 152,498 | 153,789 |
| Wechsel zwischen Kontakten | 694 | 152,125 | 147,769 | 143,636 |
| 1 und 16 ms je Kontakt | 118 | 170,083 | 169,281 | 147,675 |
| Ast, 0,375 ms Versatz | 1731 | 9,900 | 9,302 | 9,154 |
| Ast, 0,875 ms Versatz | 1500 | 6,134 | 5,841 | 5,828 |

![Änderung des mittleren quadratischen Fehlers durch die zusätzliche Druckvorhersage. Die Reihenfolge der Kontakte spielt bei beiden Zeitversätzen eine Rolle.](pressure-cost.svg)

Die beiden Diagramme haben unterschiedliche Skalen. Negative Werte bedeuten geringere Fehler. Die erste Ziffer links bezeichnet die Reihenfolge der Kontakte. 0 steht für aufsteigend, 1 für absteigend und 2 für gemischt. Die zweite Ziffer zeigt einen von drei Startpunkten im Übertragungszyklus. Bei 0,375 ms sank der Gesamtmittelwert, obwohl sich nur drei von neun Reihen verbesserten. Bei 0,875 ms verbesserten sich sechs Reihen, drei davon um weniger als 0,01 %.

Für den verbleibenden Zeitanteil h und die Druckvorhersage x beträgt die Korrektur `h × (a + b × x)`. Wir passen die Koeffizienten an die bisherigen Kostenfehler mit der Methode der kleinsten Quadrate und dem Strafterm `0,25 × b²` an. Bei alleiniger Korrektur der mittleren Abweichung ist b null. Beide Varianten erhalten die Kosten der bereits unterwegs befindlichen Signale. Jeder Fuß trennt Einzelmessungen, Mittelwerte verschiedener Dauer und den Druckzustand beim ersten Impuls. Eine Bewertung erfordert Vorerfahrung für beide Vorhersagen und ein abgeschlossenes Beispiel für die Korrektur. Eine unabhängige Rechnung bestätigte 3456 synthetische Kontakte und 15.066 Fälle am Ast.

[Pepperberg variierte bei Alex die Beispiele für Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/). Die getrennte Betrachtung vertrauter und veränderter Beispiele in *The Alex Studies* regte uns an, jede Reihenfolge einzeln auszuwerten. Eine neue Reihenfolge derselben Kontakte belegt keine Übertragung auf neue Oberflächen.

## Wenn sich die Messabstände ändern

Die neue Schätzung berücksichtigt den Druckabfall und `log2(1 + SpanMs)` gemeinsam. Für beide Steigungen beträgt der Ridge-Parameter 0,25. Der Achsenabschnitt bleibt frei. Wir begrenzen die Schätzung auf [0, 1] und bewerten sie vor dem Lernen. Das erste Beispiel jeder Reihe dient zum Lernen. Die Tabelle mittelt die quadrierten Fehler einzelner Vorhersagen.

| Messung | Bewertet | Nur Druckabfall | Mit Zeit |
|---|---:|---:|---:|
| 1 ms | 218 | 0,022040 | 0,022040 |
| 4 ms | 194 | 0,060884 | 0,061982 |
| 8 ms | 159 | 0,162344 | 0,160742 |
| 16 ms | 121 | 0,027533 | 0,027810 |
| Wechsel zwischen Kontakten | 695 | 0,133208 | 0,102856 |
| 1 und 16 ms je Kontakt | 119 | 0,116262 | 0,077643 |
| Ast, Beginn um 0,375 ms versetzt | 1740 | 0,018209 | 0,018608 |
| Ast, Beginn um 0,875 ms versetzt | 1509 | 0,016534 | 0,015459 |

Vergleiche gelten innerhalb einer Zeile. Der Messzeitpunkt bestimmt mit, welche Kontakte eingehen. [Die Berechnung am bewegten Ast](tests/Measure-SupportEdge.ps1) mit `-PressureClock` mischt sofortige Übertragung mit Paketgrenzen bei 19 und 21 ms. Drei Reihenfolgen mit je drei Startpunkten im Zyklus ergeben neun Reihen pro Versatz. Bei 0,375 ms fiel der Fehler 859 Mal, stieg 492 Mal und blieb 389 Mal gleich. Die größeren Abweichungen überwogen. Bei 0,875 ms verbesserte sich der Mittelwert in allen neun Reihen.

Eine unabhängige Rechnung bestätigte die Vorhersagen für 3456 synthetische Kontakte mit Einzelmessungen und 15.066 Fälle am Ast. Bei der neuen Gruppierung blieben Signale, Energie für die Wiederauffüllung, Wärme und Wasserbilanz jedes Falls gleich. [Pepperberg variierte bei Alex die Beispiele für Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/). Wie in *The Alex Studies* werten wir veränderte Bedingungen getrennt aus. Die Aufgabe hier beschränkt sich auf die Druckvorhersage.

## Was kann ein Fehler von null verbergen?

[Der Vergleich am bewegten Ast](tests/Measure-SupportEdge.ps1) mit `-NextPressure` verwendet 279 Geschwindigkeitsgrenzen, drei Stoßzahlen und drei Reihenfolgen. Jede Folge beginnt ohne Vorerfahrung. Bei sofortiger Übermittlung (`ShiftMs = -4`) geht es darum, ob der nächste Mittelwert über 1 ms positiv ist. Das erste Ergebnis dient dem Lernen. Die Tabelle zeigt Fallzahlen pro Reihenfolge und die über drei Reihenfolgen gemittelten quadratischen Fehler.

| Kontaktbeginn | Auswertbar | Weiter belastet | Bisheriger Mittelwert | Mit Druckabfall |
|---|---:|---:|---:|---:|
| 0,375 ms | 233 | 169 | 0,2033 | 0,0235 |
| 0,875 ms | 237 | 225 | 0,0494 | 0,0200 |

Bei 32 ms langen Paketen mit einer Grenze bei 21 ms verschwand im ersten Fall der Druck bei allen **233** auswertbaren Kontakten im nächsten Intervall. Im zweiten blieb er bei allen **225** erhalten. Beide Verfahren hatten nach dem ersten Beispiel einen Fehler von null. Bei einer Grenze von 19 ms blieben nur 117 und 44 auswertbare Fälle. Alle behielten Druck. Der Zeitpunkt bestimmte die Auswahl der Beispiele.

Wir mitteln den relativen Druckabfall zwischen den letzten beiden Messungen über die beteiligten Zehen. Ein Anstieg zählt als Abfall von null. Eine lineare Regression schätzt aus früheren Paaren den Anteil der weiter belasteten Zehen. Für die Steigung teilen wir die Summe der zentrierten Produkte durch die Summe der quadrierten Abweichungen des Druckabfalls plus 0,25. Die Vorhersage bleibt im Intervall [0, 1]. Keine der Schätzungen belastet die Energiebilanz. Eine unabhängige Rechnung bestätigte die Signale, die Energie zur Auffüllung sowie Wärme- und Wasseränderungen in 15.066 Zeilen.

[Pepperberg fragte Alex, wann zwei Objekte kein gemeinsames Merkmal hatten](https://pubmed.ncbi.nlm.nih.gov/16812572/). Wir greifen eine Unterscheidung aus *The Alex Studies* auf. Eine festgestellte Abwesenheit und ein fehlender Nachweis haben verschiedene Bedeutungen. Die Werte messen ausschließlich eine sensorische Vorhersage.

## Kann ein Impuls den Halt bestätigen?

Bei gleicher Mechanik variierten wir den Zeitpunkt des ersten Kontakts. [Der getrennte Vergleich](tests/Measure-SupportEdge.ps1) mit `-ContactEnergy` nutzt 279 verschiedene Geschwindigkeitsgrenzen aus der Berechnung für einen bewegten Ast nach einer Änderung der Anfluggeschwindigkeit. Jede Grenze wurde mit den Stoßzahlen 0,25, 0,5 und 1 kombiniert. Manche Grenzen sind möglicherweise unerreichbar. Die Zahlen beschreiben die Modellfälle.

| Kontaktbeginn | Erstes weitergeleitetes Signal für Druckanstieg beim Entlasten | Nach dem Ablösen | Kein Signal |
|---|---:|---:|---:|
| 0,375 ms | 169 | 645 | 23 |
| 0,875 ms | 225 | 591 | 21 |

Bei 56 Paaren hatte sich der Fuß im ersten Fall gelöst und war im zweiten noch belastet. Alle gehörten zur elastischen Kontrolle. In beiden Fällen war die mittlere Last der letzten Millisekunde positiv. Im Kanal für Druckanstieg stimmten die Zahlen der ausgesandten, angekommenen und weitergeleiteten Impulse in jedem Schritt bis einschließlich 21 ms überein. Die momentane Kraft unterschied sich. Bei zwei weiteren Paaren trat ein zuvor fehlendes Signal nach dem Ablösen auf.

[Pepperberg untersuchte, wie Alex das Fehlen eines Merkmals mitteilte](https://pubmed.ncbi.nlm.nih.gov/16812572/). In Anlehnung an diese Unterscheidung aus *The Alex Studies* erfassen wir fehlende Sinnesdaten getrennt von einer gemessenen Kraft von null. Ein Kanal kann trotz Belastung stumm bleiben. Der Vergleich prüft weder Begriffsverständnis noch Verhalten.

Pro Aufprall enthält die Ausgabe die Schritte 1–32 und 96. Bei einer Stoßzahl e bleibt im Modell von jedem Zuwachs an Stauchung der Anteil 1 − e² bestehen. Bei maximaler Last steht der Anteil e² der anfänglichen relativen Energie zur Rückgabe bereit. Ein Viertel des mechanischen Verlusts rechnen wir als Wärme an. Die Signalwärme und die Wasserbilanz folgen den im Modell ausgelösten Impulsen. Wir haben den Druckverlauf und die Signale für alle 55.242 Zeilen unabhängig nachgerechnet. Kein Ergebnis greift in die Flugsteuerung ein.

## Was bringt eine Teilansicht?

[Bei Graupapageien beeinflussten zuvor gelernte Objektnamen den Erwerb von Farbbezeichnungen](https://pubmed.ncbi.nlm.nih.gov/10994837/). In Anlehnung an die Trennung von Vorerfahrung und späterer Prüfung in *The Alex Studies* variierten wir die Teilinformationen der ersten 128 Begegnungen. Die folgenden 128 vollständigen Ergebnisse blieben bei jeder Vorgeschichte gleich. Dieser synthetische Vergleich misst Vorhersagefehler. Er kann kein Wortverständnis belegen.

[Die neue Schätzung](src/SightForecast.cs) gewichtet anfangs die Vorhersage aus vollständigen Ansichten und die bisherige Mischung mit Teilansichten gleich. Nur ein späteres vollständiges Ergebnis kann das Gewicht für das jeweilige Paar aus Laut und Detektor ändern. Ungeklärte Begegnungen lassen es unverändert.

| Spätere eindeutige Teilergebnisse | Nur vollständige Ansichten | Bisherige Mischung | Gelerntes Gewicht |
|---|---:|---:|---:|
| Eines pro Begegnung | 0,265483 | 0,264564 | 0,264883 |
| Keine | 0,265483 | 0,265464 | 0,265459 |

Jede Zeile mittelt 36.864 quadratische Fehler aus drei Vorgeschichten und 96 Reihenfolgen. Die zusätzliche Anpassung erhöhte den Fehler mit neuen Teilergebnissen. Ohne sie half sie nur wenig. Für [den Vergleich](tests/Measure-PartialVisibility.ps1) `-CombinedClock -Calibrated` jeweils mit `-CommonReturns` oder `-CompleteReturns` und den Versätzen 0, 32 und 8192 ausführen. Die einzelnen Fehler des zweiten Blocks mitteln. Der kumulierte Mittelwert umfasst beide Blöcke.

[Die gemeinsame Berechnung](src/ForecastCalibration.cs) führt pro Kontext zwei Summen. A und B sind die Schätzungen, y das Ergebnis. Mit d = (B − A)/s und r = (y − A)/s erhält B das Gewicht (0,5 + Σdr)/(1 + Σd²), begrenzt auf [0, 1]. Nur frühere Paare mit |d| über 10⁻¹² zählen. Die Skala s beträgt 1 für Wahrscheinlichkeiten und 3 für die modellierten Kosten für Aussenden und Ankunft eines Impulses. Die Summen bleiben im Sitzungsspeicher. Das Ablesen der Anzeige verändert weder die Summen noch Jakos Entscheidungen.

## Hilft die Zeitspanne bei einem neuen Kontakt?

[Beim letzten Vergleich](#wie-viel-der-impulsfolge-steht-noch-aus) gab es bei einer Verschiebung der Paketgrenze um 20 ms zwei Ausnahmen. In denselben Folgen sank der mittlere quadratische Fehler bei absteigender Geschwindigkeit von **12,178 auf 8,476** und in gemischter Folge von **12,771 auf 8,597**.

Für jeden Fuß und Druckstatus speichert das Modell den zeitlichen Verlauf für jede beobachtete Verzögerung getrennt. Zu den passenden Beispielen kommt der Mittelwert der übrigen Beobachtungen derselben Druckgruppe mit dem Gewicht eines Beispiels. So hängt eine seltene Verzögerung nicht allein von einem einzelnen Kontakt ab. Die passenden Beispiele gehen in diesen zusätzlichen Mittelwert kein zweites Mal ein. Stimmen keine oder alle Beispiele überein, bleibt die Prognose gleich. Beide Rechnungen berücksichtigen dieselben bekannten Ankünfte bis zum ursprünglichen Ende.

| Erstkontakt | Vergleichspaare | Bisheriger mittlerer quadratischer Fehler | Mit Zeitspanne | Einzelfehler kleiner / größer / gleich |
|---|---:|---:|---:|---:|
| 0,375 ms | 26.796 | 4,903 | 2,667 | 11.253 / 2.924 / 12.619 |
| 0,875 ms | 26.862 | 2,219 | 0,992 | 8.459 / 1.956 / 16.447 |

[Das Auswertungsskript](tests/Measure-SupportEdge.ps1) mit `-PressureLag` liefert pro Tabellenzeile drei Reihenfolgen und elf Verschiebungen der Grenze von 32-ms-Paketen. Rund um die frühere Ausnahme kamen 19, 21 und 22 ms hinzu. Jede der 66 Folgen startet mit leerem Speicher und denselben 279 Geschwindigkeitsgrenzen am bewegten Ast bei drei Stoßzahlen. Die Simulation mit Erstkontakt bei 0,875 ms prüft das erneute Lernen bei einer anderen Abtastphase.

Eine separate [Drucksimulation](tests/Measure-PressureTransfer.ps1) zeigt eine Grenze. Bei dreieckigen Impulsen von 9 bis 42 ms mit wechselndem Zeitpunkt des Maximums **stieg der Fehler von 69,827 auf 77,308** in 324 Vergleichspaaren. Bei Sinushalbwellen von 20 ms sank er von 17,756 auf 2,925. Beim Wechsel der Dreiecksimpulse von 13 auf 33 ms zur Hälfte der Folge sank er von 45,250 auf 31,248. Jede Folge umfasst 384 Eingaben. Die Zahl der Bewertungen hängt davon ab, wann ein Anstiegsimpuls entstand und frühere Beispiele vorlagen. Da sich Formen und Reihenfolgen unterscheiden, bleibt die Ursache offen.

[Pepperberg legte Alex neue Objektpaare vor](https://doi.org/10.3758/BF03205051). Wir übernehmen die Trennung von Vorerfahrung und erster Bewertung eines neuen Beispiels. Jede Prognose wird bewertet, bevor das Ergebnis die beiden Profile verändert. Diese Zahlen messen die zeitliche Vorhersage im Modell und belegen kein Begriffslernen.

## Wie viel der Impulsfolge steht noch aus?

Die Anzeige unterscheidet zwei Zeiträume. [Die bisherige Schätzung](#verbessert-der-druckwert-die-vorhersage) umfasst die 32 ms ab Empfang. Die neue Schätzung endet 32 ms nach dem ersten Anstiegsimpuls. Trifft das Paket sechs Millisekunden nach diesem Impuls ein, bleiben 26 ms für die Vorhersage.

Für jeden Fuß zählt das Modell die ausgesandten Impulse und die Relaisimpulse pro Millisekunde nach Beginn. Es trennt die Beobachtungen nach dem Druckstatus der meldenden Zehen. Beide Verfahren berücksichtigen die bis zum Ende eintreffenden Impulse, die bereits unterwegs sind. Die eine Schätzung verteilt frühere Kosten gleichmäßig auf die möglichen Zeitpunkte. Die andere nutzt den gelernten zeitlichen Verlauf. Nur bis einschließlich Millisekunde 29 ausgesandte Impulse können bis Millisekunde 32 ankommen.

| Geschwindigkeitsfolge | Vergleichspaare | Mittlerer quadratischer Fehler bei Gleichverteilung | Mit gelerntem Verlauf | Verschiebungen mit geringerem Fehler |
|---|---:|---:|---:|---:|
| Aufsteigend | 6.496 | 5,223 | 2,357 | 8 von 8 |
| Absteigend | 6.496 | 6,509 | 2,304 | 7 von 8 |
| Gemischt | 6.496 | 4,579 | 2,365 | 7 von 8 |

Bei einer Verschiebung der Paketgrenze um 20 ms **stieg** der mittlere quadratische Fehler in absteigender Folge von 11,755 auf 12,178 und in gemischter Folge von 12,506 auf 12,771. Bei sofortiger Übertragung waren beide Vorhersagen gleich. Die Verschiebung bestimmt die Lage der Paketgrenze. Das Alter eines Impulses beim Empfang hängt davon ab, wann die Zelle feuerte.

Die Verschiebung um 20 ms zeigt eine Grenze des Verfahrens. Bei positivem Druckwert lagen in einer Folge 35 erste Impulse bei 18 ms und 82 bei 19 ms. Nach Abzug der bekannten Ankünfte (`Actual − 2 × Incoming`) betrugen die mittleren Restkosten **11,357 und 1,927**. Das Modell fasst beide Gruppen zusammen. Mit dem Zeitpunkt des ersten Impulses ändert sich auch die verbleibende Zeit. Die Differenz lässt sich keiner einzelnen Ursache zuschreiben.

[Das Auswertungsskript](tests/Measure-SupportEdge.ps1) kombiniert mit `-BurstTiming` pro Folge 279 Geschwindigkeitsgrenzen am bewegten Ast mit drei Stoßzahlen. Wir schicken identische Druckmittelwerte von je 1 ms in Paketen von 32 ms und verschieben die Grenzen in Viererschritten von 0 bis 28 ms. `ShiftMs = -4` kennzeichnet die separate Kontrolle mit sofortiger Übertragung. Jede Folge beginnt mit leerem Speicher. Bei 23 der 837 Kontakte fehlte der Anstiegsimpuls. Zwei lieferten die ersten Beispiele. Die übrigen 812 Prognosen wurden vor der Aktualisierung des Speichers bewertet.

[Pepperberg legte Alex neue Objektpaare vor](https://doi.org/10.3758/BF03205051). Wir übernehmen die methodische Trennung zwischen Vorerfahrung und erster Bewertung. Die wiederholten Simulationen messen allein die Signalkosten.

## Verbessert der Druckwert die Vorhersage?

[Das Modell](src/PlantarAfferents.cs) erfasst pro Fuß den ersten Impuls für Druckanstieg nach 32 ms ohne einen solchen Impuls. Gleichzeitige Meldungen zählen einmal. Entscheidend ist, ob im selben Intervall mindestens eine der meldenden Zehen einen positiven Druckwert hatte. Beide Prognosen berücksichtigen die bereits unterwegs befindlichen Impulse gleich. Für die übrigen Kosten nutzt eine Prognose alle früheren Beobachtungen, die andere nur solche mit gleichem Druckstatus.

Die Prognose beginnt am Ende des empfangenen Datenpakets. Ein bereits 32 ms alter Beginn entfällt. Eine Datenlücke verwirft offene Beobachtungen. Das erste Beispiel jeder Gruppe dient dem Lernen und bleibt unbewertet. Fehlt der Impuls, entsteht kein Beispiel. Diese Unterscheidung greift die Frage auf, [wie Alex beim Vergleich von Objekten das Fehlen eines Merkmals anzeigte](https://pubmed.ncbi.nlm.nih.gov/16812572/). Hier messen wir nur den Vorhersagefehler.

![Bei aufsteigender Geschwindigkeit sinkt der mittlere quadratische Fehler mit Druckinformation bei allen acht Zeitversätzen. Beide Kurven erreichen ihr Maximum bei 0,500 ms.](burst-demand.svg)

Orange Kreise stehen für alle früheren Beobachtungen, grüne Quadrate für diejenigen mit gleichem Druckstatus. Die horizontale Achse zeigt den Zeitversatz bis zum Kontakt in Millisekunden. Die vertikale Achse zeigt den mittleren quadratischen Fehler in quadrierten Kosteneinheiten.

| Reihenfolge | Vergleichspaare | Alle Beobachtungen | Gleicher Druckstatus | Fehler mit Druckwert kleiner / größer / gleich |
|---|---:|---:|---:|---:|
| Aufsteigend | 6.504 | 17,138 | 11,835 | 4.390 / 1.178 / 936 |
| Absteigend | 6.504 | 17,105 | 11,991 | 5.210 / 1.294 / 0 |

[Das Auswertungsskript](tests/Measure-SupportEdge.ps1) mit `-BurstDemand` kombiniert 279 verschiedene Geschwindigkeitsgrenzen am bewegten Ast mit drei Stoßzahlen und acht Zeitversätzen. Bei jedem Versatz startet der Speicher leer. Die umgekehrte Reihenfolge verwendet dieselben Kontakte. Pro Richtung fehlte 176 Mal ein Anstiegsimpuls. 16 Fälle waren Erstbeobachtungen. Erst nach der Bewertung aktualisieren wir die Mittelwerte. Aus dieser Rechnung lässt sich kein sicherer Griff ableiten.

## Half der kurze Blick bei derselben Rückkehr?

Der Hinweis zur Objektwahrnehmung vergleicht jetzt [die gelernte Mischung](#helfen-frühere-fehler-beim-gewichten-von-erinnerungen) mit einer Vorhersage aus vollständigen Beobachtungen allein. Bei einer späteren vollständigen Rückkehr bewerten wir beide anhand derselben Ziele. Jede geeignete Rückkehr zählt einmal. Die Anzeige nennt die Anzahl kleinerer, größerer und gleicher quadratischer Fehler sowie den mittleren Fehler der Mischung. Abweichungen bis 10⁻¹² gelten als Gleichstand.

Die Teilbeobachtungen der ersten 128 Begegnungen waren ausgeglichen. In 96 Reihenfolgen der nächsten 128 Begegnungen variierten wir die Zahl der verfügbaren Teilergebnisse. Die vollständigen Beobachtungen blieben gleich.

| Spätere Teilergebnisse | Fehler kleiner | Fehler größer | Gleichstand | Mittlerer Fehler mit Teilbeobachtungen |
|---|---:|---:|---:|---:|
| Eines pro Begegnung | 5.776 | 5.492 | 1.020 | 0,264370 |
| Keine | 4.696 | 4.696 | 2.896 | 0,265481 |

Mit vollständigen Beobachtungen allein lag der mittlere Fehler in beiden Fällen bei 0,265483. Ohne neue Teilergebnisse hielten sich Verbesserungen und Verschlechterungen die Waage. Die Fehlerbeträge unterschieden sich dennoch leicht. Die Häufigkeit allein zeigt also nicht, wie viel das Gedächtnis beitrug.

[Das Skript](tests/Measure-PartialVisibility.ps1) mit `-CombinedClock -Effect` jeweils für `-CommonReturns` und `-CompleteReturns` mit den Startwerten 0, 32 und 8192 ausführen. Für die Tabelle in jeder ausgegebenen Zeile der Gruppe `Balanced` die Werte `CheckedLoss` und `FullOnlyLoss` vergleichen. Die letzten vier Spalten enthalten auch den ersten Abschnitt. [Pepperberg variierte die Objektpaare, die Alex zu sehen bekam](https://pubmed.ncbi.nlm.nih.gov/16812572/). Wir bewerten hier nur Vorhersagen. Daraus lässt sich keine Worterkennung bei Jako ableiten.

## Helfen frühere Fehler beim Gewichten von Erinnerungen?

Im [vorigen Vergleich](#wie-schnell-sollte-eine-verbindung-an-gewicht-verlieren) schwächte eine Regel frühere Hinweise bei jeder Abweichung zwischen zwei Vorhersagen ab. Die zweite berücksichtigte die Größe der Abweichung. Wir gewichten diese Regeln jetzt getrennt für jeden Laut und jedes visuelle Merkmal. Beide beginnen mit gleichem Gewicht. Nach einer vollständigen Beobachtung multiplizieren wir jedes Gewicht mit exp(−0,5 × quadratischer Fehler) und normieren die Summe auf eins. Das Ergebnis gilt erst für die nächste Vorhersage. Ungeklärte Beobachtungen ändern die Gewichtung nicht.

In den ersten 128 Begegnungen stimmten alle aufgelösten Teilbeobachtungen mit dem Laut überein. In den nächsten 128 Begegnungen waren die vollständigen Beobachtungen unter beiden Bedingungen gleich. Wir variierten die Teilinformationen. Die Tabelle zeigt den mittleren quadratischen Fehler im zweiten Abschnitt über 96 Reihenfolgen. Kleinere Werte sind besser.

| Neue Teilergebnisse | Gleiche Gewichte | Gelernte Gewichte | Reihenfolgen mit Vorteil für gelernte Gewichte |
|---|---:|---:|---:|
| Ausgeglichen | 0,264902 | 0,264956 | 11/96 |
| Keine | 0,265546 | 0,265539 | 78/96 |

Die Unterschiede waren klein. Die gelernte Gewichtung übernahm die frühere Präferenz in eine veränderte Situation. Als wieder ausgeglichene Beobachtungen eintrafen, passte sie sich oft zu langsam an. Beide Regeln bleiben für weitere Vergleiche erhalten.

[Das Skript](tests/Measure-PartialVisibility.ps1) mit `-CombinedClock` und entweder `-CommonReturns` oder `-CompleteReturns` aufrufen, jeweils mit den Startwerten 0, 32 und 8192. Bei gleicher Gewichtung mitteln wir die Vorhersagen vor der Bewertung. Die letzten beiden Spalten zeigen den Anteil der abstandsabhängigen Regel vor und nach jeder Begegnung. [Pepperberg prüfte Alex mit neuen Objektpaaren](https://pubmed.ncbi.nlm.nih.gov/16812572/). Wir übernehmen die Trennung von früheren Erfahrungen und späterer Bewertung. Aus diesem experimentellen Modell lässt sich kein Begriffsverständnis ableiten.

## Wie schnell sollte eine Verbindung an Gewicht verlieren?

Zwei Vorhersagen können um 0,001 oder um 0,5 auseinanderliegen. Sollten beide Vergleiche die Verbindung zwischen Laut und Objektmerkmal gleichermaßen altern lassen? In einer [parallelen Rechnung](src/SightForecast.cs) bleibt von früheren Hinweisen der Anteil 2^(−d²/4) erhalten. Dabei ist *d* die Differenz der vorhergesagten Wahrscheinlichkeiten mit und ohne Teilbeobachtungen. Bei 0,5 halbiert sich der frühere Beitrag nach 16 Vergleichen. Bei fast gleichen Vorhersagen klingt er viel langsamer ab. Beide Zuverlässigkeitsgewichte ändern sich erst nach der Bewertung der vollständigen Beobachtung.

Wir verwendeten drei Gruppen mit je 32 Reihenfolgen. Auf 128 Begegnungen folgten jeweils [128 neue, über alle Vorgeschichten abgestimmte Begegnungen](#wenn-ein-kurzer-blick-nichts-verrät). Die Tabelle zählt die Reihenfolgen, bei denen die neue Rechnung im zweiten Abschnitt einen kleineren mittleren quadratischen Fehler ergab als die bisherige.

| Frühere Teilbeobachtungen | Ein Teilergebnis pro neuer Begegnung | Keine neuen Teilergebnisse |
|---|---:|---:|
| Ausgeglichen | 54/96 | 44/96 |
| Nur bestätigend | 18/96 | 79/96 |
| Nur widersprechend | 77/96 | 83/96 |

Nach ausschließlich bestätigenden Beobachtungen blieb das Gewicht für Teilergebnisse beim langsamen Abklingen oft niedrig, selbst wenn wieder ausgeglichene Beobachtungen folgten. Kein Verfahren lag unter allen Bedingungen vorn. Die Zahlen beschreiben die gewählten Reihenfolgen ohne Anspruch auf statistische Signifikanz.

[Das Skript](tests/Measure-PartialVisibility.ps1) getrennt mit `-CommonReturns` und `-CompleteReturns` aufrufen, jeweils mit und ohne `-ContrastClock` und mit den Startwerten 0, 32 und 8192. Pro Reihenfolge und Vorgeschichte den Mittelwert von `CheckedLoss` vergleichen. [Pepperberg und Wilcox](https://pubmed.ncbi.nlm.nih.gov/10994837/) untersuchten, wie sich frühere Bezeichnungen bei Graupapageien auf das spätere Lernen von Farbbezeichnungen auswirkten. Hier prüfen wir den Einfluss früherer Hinweise auf spätere Vorhersagen. Das belegt weder das Lernen einer Bezeichnung noch eine biologische Rate des Vergessens.

## Wenn ein kurzer Blick nichts verrät

Wir wiederholten [den Vergleich der drei Vorgeschichten](#wie-lange-wirken-frühere-beobachtungen-nach) mit demselben Laut, derselben Reihenfolge vollständiger Beobachtungen und zwei kurzen Einblicken pro Begegnung. Diesmal blieben im zweiten Abschnitt beide Einblicke ungeklärt. Ein unbekanntes Ergebnis lieferte weder Hinweise für noch gegen den Laut. Im vorigen Vergleich lieferte pro Begegnung ein Einblick ein Ergebnis.

Wie stark wich der Vorhersagefehler vom Fehler bei ausschließlich vollständigen Beobachtungen ab? Jede Zahl ist der mittlere absolute Unterschied der quadratischen Fehler bei dieser Begegnung über 32 Reihenfolgen und drei Vorgeschichten.

| Begegnung im neuen Abschnitt | Beide ungeklärt | Ein Ergebnis verfügbar |
|---|---:|---:|
| 1 | 0,017064 | 0,015040 |
| 16 | 0,001519 | 0,012372 |
| 64 | 0,00000031 | 0,013839 |
| 128 | < 0,00000001 | 0,012702 |

Ohne neue Teilergebnisse näherten sich die Schätzungen an. Das mittlere Gewicht der Schätzung, die auch frühere Teilbeobachtungen verwendet, lag am Ende noch zwischen 0,493 und 0,501. Am Gewicht allein lässt sich kaum ablesen, wie stark es die Vorhersage verändert.

[Das Skript](tests/Measure-PartialVisibility.ps1) einmal mit `-CompleteReturns -Offset 32` und einmal mit `-CommonReturns -Offset 32` ausführen. In jeweils 12.288 Zeilen lassen sich `CheckedLoss` und `FullOnlyLoss` vergleichen. [Pepperberg untersuchte, wie Alex das Fehlen eines gemeinsamen oder unterschiedlichen Merkmals mitteilte](https://pubmed.ncbi.nlm.nih.gov/16812572/). Hier unterscheiden wir fehlende Informationen von einem negativen Ergebnis eines Detektors. Daraus lässt sich kein Begriffslernen bei Jako ableiten.

## Wie lange wirken frühere Beobachtungen nach?

Wir verfolgten [das Gewicht für Teilbeobachtungen](#wie-viel-gewicht-bekommt-ein-kurzer-blick) über zwei Blöcke. Bei den ersten 128 Begegnungen stimmten die einbezogenen Teilergebnisse zur Hälfte, immer oder nie mit dem Laut überein. Für jede der 32 Reihenfolgen erhielten die drei Lerngeschichten anschließend exakt dieselben 128 neuen Begegnungen. Wir behielten sowohl die früheren Beobachtungen als auch die Gewichte bei. Der neue Block war insgesamt ausgewogen.

| Frühere Teilbeobachtungen | Vor dem neuen Block | Nach 16 | Nach 64 | Nach 128 |
|---|---:|---:|---:|---:|
| Ausgewogen | 0,528 | 0,537 | 0,530 | 0,562 |
| Nur bestätigend | 0,215 | 0,326 | 0,493 | 0,559 |
| Nur widersprechend | 0,505 | 0,527 | 0,529 | 0,562 |

Die Tabelle zeigt das mittlere Gewicht der Schätzung, die auch Teilbeobachtungen berücksichtigt. Die erste Vorhersage nutzte das vorhandene Gewicht. Die neue Begegnung konnte erst die nächste Vorhersage ändern. Ähnliche Mittelwerte am Ende belegen keine identischen Lerngeschichten. Die mittleren quadratischen Fehler im neuen Block betrugen der Reihe nach 0,26375, 0,26391 und 0,26367.

[Die Rechnung](tests/Measure-PartialVisibility.ps1) mit `-CommonReturns -Offset 32` ausführen. Die 12.288 Zeilen enthalten nur den zweiten Block. Den Wert `PriorShare` der ersten Begegnung mit `NextShare` an den drei späteren Messpunkten vergleichen. [Pepperberg variierte die Alex vorgelegten Gegenstandspaare](https://pubmed.ncbi.nlm.nih.gov/16812572/). Wir trennen frühere Erfahrung und spätere Vergleiche bei der Untersuchung eines Detektors. Daraus lässt sich kein Verständnis eines Objektnamens bei Jako ableiten.

## Wie viel Gewicht bekommt ein kurzer Blick?

Im [vorigen Vergleich](#welche-beobachtungen-zählen-als-beleg) konnten Teilbeobachtungen trotz gleicher Anzahl in die Irre führen. Die [neue Schätzung](src/SightForecast.cs) führt ein eigenes Gewicht für jede Kombination aus Laut und Objektdetektor. Beide Vorhersagen erhalten anfangs den gleichen Anteil. Vor jedem Lernschritt wird die ganze Begegnung bewertet. Bei ungeklärtem Ergebnis oder identischen Vorhersagen bleiben Gewicht und bisherige Beiträge unverändert.

In der Tabelle ist *w* der Anteil der Vorhersage, die auch Teilbeobachtungen nutzt. Wir kombinierten die Wahrscheinlichkeiten vor der Berechnung des quadratischen Fehlers. Kleinere Werte sind besser. Die erste Spalte gibt an, welcher Anteil der einbezogenen Teilbeobachtungen zum Laut passte. Bei den vollständigen Begegnungen war es immer die Hälfte.

| Übereinstimmung | Nur vollständig | Mit Teilbeobachtungen | Gleich gewichtet | Gelerntes Gewicht | Mittleres w am Ende |
|---|---:|---:|---:|---:|---:|
| Die Hälfte | 0,26786 | 0,26599 | 0,26630 | 0,26646 | 0,544 |
| Alle | 0,26786 | 0,28568 | 0,27405 | 0,27196 | 0,209 |
| Keine | 0,26786 | 0,26753 | 0,26451 | 0,26635 | 0,501 |

![Quadratischer Fehler nach Übereinstimmung. Nur in der mittleren Zeile schneidet die gelernte Gewichtung besser ab als die Gleichgewichtung.](evidence-share.svg)

In der mittleren Zeile schnitt die gelernte Gewichtung in allen 64 neuen Reihenfolgen besser ab als die Gleichgewichtung. In der letzten Zeile gewann jedes Mal die Gleichgewichtung. Die [Anzeige](src/CareReading.cs) zeigt beide Fehler. Wie gut die Verfahren in einem echten Zimmer funktionieren, lässt sich aus diesen Reihen nicht ableiten.

Wenn sich die Vorhersagen bei vollständiger Sicht unterscheiden, ist *a* die Vorhersage allein aus vollständigen Ansichten, *d* die andere Vorhersage abzüglich *a* und *y* das Ergebnis. Das nächste Gewicht ergibt sich aus *(0,5 + Σ d(y − a)) / (1 + Σ d²)*, begrenzt auf [0, 1]. In jeder Summe halbiert sich der Beitrag nach 16 aussagekräftigen Vergleichen. Diese Zahl ist eine Modellannahme. [Pepperberg legte Alex neue Gegenstandspaare vor](https://pubmed.ncbi.nlm.nih.gov/16812572/). Wir übernahmen die Trennung von früheren Beispielen und neuen Vergleichen. Unser Maß ist der Vorhersagefehler eines Detektors.

Für die Tabelle [die Sichtbarkeitsrechnung](tests/Measure-PartialVisibility.ps1) mit `-Reliability` zweimal ausführen, einmal mit `-Offset 32` und einmal mit `-Offset 8192`. Je Bedingung über die 64 Reihenfolgen mitteln. Mit den ersten 32 Reihenfolgen verglichen wir zwei Stärken der anfänglichen Gewichtung. Diese Reihen sind in der Tabelle ausgeschlossen. [Die getrennte Szenenrechnung](tests/Measure-SightForecast.ps1) gibt mit `-ReliableTarget` das Gewicht vor und nach jeder Begegnung aus.

## Welche Beobachtungen zählen als Beleg?

Im [vorigen Vergleich](#hilft-ein-einzelnes-klares-ergebnis-beim-nächsten-mal) konnte ein eindeutig erkanntes Ergebnis zum Lernen beitragen, obwohl das zweite unklar blieb. Was passiert, wenn eines der Ergebnisse häufiger klar zu sehen ist?

In [dieser Rechnung](tests/Measure-PartialVisibility.ps1) weist ein Laut auf einen Gegenstand hin. Aus der Szene allein erhält jeder Gegenstand die Wahrscheinlichkeit 0,5. Vor jeder vollständigen Begegnung liegen zwei unvollständige Beobachtungen vor. Eine bestätigt den Hinweis, die andere widerspricht ihm. Beim ersten Gegenstand ist jeweils nur eines dieser Ergebnisse verfügbar. Der zweite bleibt beide Male ungeklärt. Für jede der 32 Reihenfolgen sind die 128 vollständigen Begegnungen unter allen drei Bedingungen identisch. Die Hälfte passt zum Laut.

| Anteil der zusätzlichen Ergebnisse, die zum Laut passen | Nur vollständige Sicht | Mit zusätzlichen Belegen | Reihen mit höherem Fehler |
|---|---:|---:|---:|
| Die Hälfte | 0,26862 | 0,26637 | 6 von 32 |
| Alle | 0,26862 | 0,28658 | 32 von 32 |
| Keine | 0,26862 | 0,26851 | 14 von 32 |

![Änderung des mittleren quadratischen Fehlers. Bei ausschließlich bestätigenden Ergebnissen liegen alle 32 Punkte rechts von null.](partial-visibility.svg)

Jeder Punkt steht für eine Reihenfolge. Die weißen Striche zeigen die mittleren Änderungen. Orange bedeutet einen höheren Fehler. Bevor das Modell einem Laut ein negatives Gewicht gibt, verlangt es übereinstimmende Hinweise aus mehreren Begegnungen. Eine umgekehrte Auswahl muss daher die Wirkung nicht spiegeln.

Zum Nachrechnen mit `-ChecksFolder` das Verzeichnis der separaten Testversion angeben und beide Fehlerspalten getrennt nach `Visibility` mitteln. Alle Reihen enthalten gleich viele Aktualisierungen. Damit prüfen wir den Einfluss der Auswahl auf die Schätzung. [Pepperberg variierte die Alex vorgelegten Gegenstandspaare](https://pubmed.ncbi.nlm.nih.gov/16812572/). Unsere synthetischen Ergebnisse messen kein Wortverständnis.

## Hilft ein einzelnes klares Ergebnis beim nächsten Mal?

Im [Sehmodell](src/SightForecast.cs) bestätigen zwei aufeinanderfolgende Sichtungen ein Ziel. Eine einzelne Sichtung bleibt ungeklärt. Bleibt die Erkennung in einem auswertbaren Zeitfenster ganz aus, zählt das als negatives Ergebnis des Detektors. Über Gegenstände außerhalb des Blickfelds sagt das wenig aus.

Für jedes Paar aus Laut und Ziel beginnt eine zweite Schätzung mit einer Kopie des bisherigen Verlaufs vollständiger Begegnungen. Bei unvollständiger Sicht lernt sie nur für **Ziele mit eindeutigem Ergebnis** dazu. Das Gewicht ändert sich nur, wenn sich die Vorhersagen mit und ohne Laut unterscheiden. Ein ungeklärtes Ergebnis lässt diese Verbindung nicht altern. Beide Schätzungen nutzen denselben gemeinsamen Ausgangswert. Die [Anzeige](src/CareReading.cs) fasst die Sitzung zusammen, ohne Bilder oder Ton zu speichern.

Beim nächsten vollständigen Vergleich mit derselben Verbindung und unterschiedlichen Vorhersagen bewerten wir beide Schätzungen **vor** dem Lernen. Wir mitteln die quadrierten Wahrscheinlichkeitsfehler über beide Ziele, auch wenn eine Vorhersage gleich blieb. Kleinere Werte sind besser.

| Zuordnung | Nur vollständige Sicht | Mit zusätzlichen Beobachtungen | Fehler kleiner | Fehler größer |
|---|---:|---:|---:|---:|
| Stabil | 0,15295 | 0,14787 | 63 | 0 |
| Wechsel nach 64 Begegnungen | 0,19598 | 0,18146 | 62 | 1 |
| Wechsel alle acht Begegnungen | 0,26555 | 0,26275 | 46 | 17 |

![Änderung des Fehlers über 128 Begegnungen. In der letzten Reihe steigt der Fehler nach Wechseln wiederholt an.](visible-pair.svg)

Die Reihen folgen der Tabelle. Jeder Balken zeigt den Fehler mit zusätzlicher Beobachtung abzüglich des Fehlers bei ausschließlich vollständiger Sicht. Türkis liegt unter null, Orange darüber. Beim ersten Vergleich nach dem einmaligen Wechsel, Begegnung 66, stieg der Fehler um 0,00354.

[Den Export](tests/Measure-SightForecast.ps1) mit `-ResolvedTarget` in einer separaten Testversion ausführen. In der [Testreihe](tests/SightForecastChecks.cs) wechseln sich zwei Laute ab. Jede gemischte Reihe enthält 64 unvollständige und 64 vollständige Begegnungen. Eine vollständige Begegnung liegt vor der ersten unvollständigen Beobachtung ihres Lauts. Bei durchgehend vollständiger Sicht beginnt kein Vergleich. Vertauschte Ziele, ein verzögerter Beginn oder eine eingeschobene Szene ergaben dieselben Werte. Diese Wiederholungen prüfen die Symmetrie und liefern keine unabhängigen Beobachtungen.

In [Pepperbergs Studie mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) konnte ein Graupapagei angeben, ob zwei Gegenstände ein gemeinsames oder unterschiedliches Merkmal hatten. Das gab uns Anlass, ein eindeutiges negatives Ergebnis von Ungewissheit zu trennen. Die Vorhersage eines Detektorergebnisses belegt kein Verständnis von Abwesenheit.

## Welche Kosten lassen sich im vierten Schritt eingrenzen?

Den [Vergleich am beweglichen Ast](tests/Measure-SupportEdge.ps1) mit `-Fourth` ausführen. Für 4.770 Fälle mit möglicher Änderung des Anflugtempos nach der ersten Schätzung untersuchten wir beide Grenzen der Annäherungsgeschwindigkeit. Wir hielten die Eingabe bei 16 ms an, berechneten die Grenzen und gaben erst dann den nächsten Lastwert ein. Jede Zeile umfasst 9.540 berechnete Grenzwerte. Manche Geschwindigkeiten sind möglicherweise unerreichbar.

| Lastdauer | Erster Impuls bis 19 ms | Erster Impuls bei 20 ms | Später | Keiner bis 128 ms | Teilkosten unbestimmt |
|---:|---:|---:|---:|---:|---:|
| 8 ms | 7.780 | 210 | 140 | 1.410 | 280 |
| 16 ms | 60 | 1.680 | 5.760 | 2.040 | 1.080 |
| 32 ms | 0 | 0 | 4.890 | 4.650 | 0 |

Für alle **20.780** Fälle ohne ersten Impuls nach 19 ms ließ sich bestimmen, ob er bei 20 ms auftreten würde. Das separate Beispiel mit zwei Kontaktstellen zeigt die Grenze dieser Sicherheit.

Die letzte Spalte zählt sämtliche Grenzwerte, bei denen die Summe aus [drei Kostenanteilen](src/HeatWaterBalance.cs) noch offen war. Wir bewerteten Aussendungen bei 17 ms, deren Ankunft bei 20 ms und Relaisimpulse bei 20 ms mit 1, 2 und 0,5 relativen Einheiten. Auch die Kanäle für anhaltenden und fallenden Druck zählen mit. Frühere Ankünfte und Aussendungen in den Zwischenschritten haben eigene Kosten. Die Kanalgrenzen können zusammen einen größeren Bereich ergeben, als mit einer einzelnen Last erreichbar ist.

[Bei Landungen von Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) wurden Kräfte an Sitzstangen gemessen. In unserer Rechnung blieben mechanische Wärme und das Wasseräquivalent für die Kühlung je Geschwindigkeitsgrenze gleich. Den relativen Signalkosten ist kein Gegenwert in Joule oder Wasser zugeordnet.

## Welcher Teil der Signalkosten steht bereits fest?

[Compare-Upcoming.ps1](tests/Compare-Upcoming.ps1) mit `-Committed` ausführen und über `-ChecksFolder` das Verzeichnis der separaten Testversion angeben. Wir lasen jeden der 128 Kontakte zu sieben Zeitpunkten ab und vertauschten dann die Füße. Die Ergebnisse stimmten überein. Die Tabelle zeigt den mittleren quadratischen Fehler für die Wahrscheinlichkeit eines ersten Impulses im Kanal für steigenden Druck bis zum Ende der 125 ms. Nur Fälle mit beiden Schätzungen gehen in den Vergleich ein. Kleinere Werte sind besser.

| Vergangen | Noch offen | Vergleichbar | Vorgeschichte | Zustand und Vorgeschichte |
|---:|---:|---:|---:|---:|
| 0 ms | 128 | 126 | 0,10930 | 0,10930 |
| 4 ms | 96 | 93 | 0,12377 | 0,12456 |
| 6 ms | 64 | 62 | 0,18684 | 0,18140 |
| 8 ms | 48 | 47 | 0,23929 | 0,23929 |
| 19 ms | 48 | 46 | 0,23483 | 0,00734 |
| 20 ms | 16 | 15 | 0,02252 | 0,02252 |
| 124 ms | 16 | 15 | 0,02252 | 0 |

Bei 4 ms sanken **31** Fehler, **15** stiegen und **47** blieben gleich. Die Zunahmen überwogen in der Summe. Der große Unterschied bei 19 ms erklärt sich zum Teil daraus, dass viele Impulse in dieser Folge bereits einen Schritt später eintrafen.

Bei 19 ms standen 32 weitere Relaisimpulse mit insgesamt 16 relativen Kosteneinheiten fest. Die [Kostenrechnung](src/HeatWaterBalance.cs) zählt sie einmal. Künftige Aussendungen sind noch offen. Den relativen Einheiten ist kein Gegenwert in Joule oder Wasser zugeordnet.

Separat berechneten wir [Geschwindigkeitsgrenzen für einen beweglichen Ast](tests/Measure-SupportEdge.ps1) bei möglicher Änderung des Anflugtempos. Dazu in der Ausgabe von `-EntryPulse` die Belastungen mit 16 ms Dauer auswählen. Bei 7.800 von 9.540 Grenzwerten fehlte nach 20 ms noch der erste Impuls. In 4.080 dieser Fälle kam er bei 21–23 ms. Beide Grenzen jedes Bereichs zählen, auch wenn einzelne Werte unerreichbar sein können. [Bei Landungen von Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) wurden Kräfte gemessen. Die Zahlen hier stammen aus simulierten Lasten.

## Wie weit kann sich die erste Antwort verschieben?

Für 4.770 Fälle mit beweglichem Ast verglichen wir die untere und obere Grenze der Annäherungsgeschwindigkeit. Dabei kann sich das Tempo nach der ersten Schätzung ändern. Für beide Grenzen bestimmten wir den ersten Relaisimpuls nach dem Kontakt. Die Grenzen können weiter auseinanderliegen als die erreichbaren Geschwindigkeiten. Pro Fall liegen zwei Berechnungen vor.

![Bei 8, 16 und 32 ms Belastungsdauer lagen die ersten Impulse in 330, 520 und 1260 Fällen mehr als 3 ms auseinander.](response-gap.svg)

Die Zeilen geben die Belastungsdauer an. Blau steht für 1–3 ms Unterschied, Orange für 4–7 ms. Bei Grau fehlte der Impuls an mindestens einer Grenze. Der Abstand bleibt dann unbestimmt. Für die Auswertung die [Zeilen von `-EntryPulse`](tests/Measure-SupportEdge.ps1) nach `ClosingWorkRow` und `DurationMs` paaren und die beiden ausgefüllten Werte von `FirstMs` vergleichen. In Fall 4769 bei 32 ms Belastung kam der erste Impuls an der langsameren Grenze nach 36 ms und an der schnelleren nach 29 ms.

[Bei Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) wurden Kontaktkräfte an Messstangen erfasst. Unsere Lastverläufe, die Verzögerung von 3 ms und das Zeitfenster von 125 ms sind Modellannahmen. Die Zeitunterschiede stammen aus der Simulation.

In der separaten [Berechnung für beide Füße](tests/Compare-Upcoming.ps1) waren über 128 Anfänge hinweg insgesamt **144 Signale** in den drei Sinneskanälen des zweiten Fußes unterwegs. Ihre Ankunft kostete 288 der insgesamt 632 relativen Einheiten und wurde nur einmal gezählt. [Die Rechnung](src/PlantarAfferents.cs) berücksichtigt nur Signale, die bis zum Ende des Zeitfensters eintreffen. Nach 4 ms war in diesen Versuchen keines mehr unterwegs, dennoch standen noch 328 Einheiten für spätere Aktivität aus. Ein ankommendes Signal löst nicht zwingend einen Relaisimpuls aus. Die [Energiebilanz](src/HeatWaterBalance.cs) trennt diese Beträge von mechanischer Wärme und Wasseräquivalent. Eine Umrechnung in den Stoffwechselbedarf eines Papageis erfolgt nicht.

## Welche Signalkosten stehen noch aus?

[Mit `-Receipt` nachrechnen](tests/Measure-SupportEdge.ps1). Nach jeweils vier Kontakten verschoben wir den Beginn um 1 ms nach hinten. Das zweite Relais folgte nach 6, 20, 4 oder 8 ms. Wir wiederholten die Folge mit vertauschten Füßen. Pro bewertbarem Versuch mittelten wir die quadratischen Fehler von der ersten Millisekunde nach dem Paket bis zur Millisekunde 125. Anschließend mittelten wir die Versuchswerte.

| Paket | Bereits eingetroffen | Bewertet | Ursprünglicher Fehler | Fehler bei berücksichtigter Stille | Verbleibende Kosten |
|---:|---:|---:|---:|---:|---:|
| 1 ms | 0 | 126 | 0,02465 | 0,02465 | 736 |
| 4 ms | 0 | 126 | 0,02487 | 0,02487 | 544 |
| 8 ms | 24 | 102 | 0,02339 | 0,02038 | 436 |
| 16 ms | 60 | 66 | 0,02579 | 0,02032 | 334 |
| 32 ms | 90 | 36 | 0,03013 | 0,02355 | 169 |

[Die Kostenrechnung](src/HeatWaterBalance.cs) umfasst den zweiten Fuß in **allen 128 Versuchen** jeder Zeile. Bei 16 ms standen 72 Aussendungen, 114 Ankünfte und 68 Relaisimpulse aus. Von den ankommenden Impulsen waren 42 bereits unterwegs. Bei relativen Kosten von 1, 2 und 0,5 ergibt das 334 Einheiten. Die frühere Arbeit wurde bereits geleistet. Es wurde keine Energie eingespart. Mechanische Wärme und Wasseräquivalent blieben gleich. Eine unabhängige Rechnung wich in allen 1.280 Zeilen um weniger als 10⁻¹² ab.

## Wie der Mittelwert einen verpassten Kontakt verdeckt

![Momentanwerte überschätzen sieben Impulse und verfehlen neun. Die gestrichelte Linie markiert 0,15 N·s/kg.](sample-phase.svg)

Die waagerechte Achse zeigt die Zeit vom Beginn einer 8 ms langen Sinushalbwelle bis zur nächsten Messung in Millisekunden. Multipliziert man jeden Momentanwert mit dem Messabstand von 16 ms, ergibt sich über alle sechzehn Anordnungen ein Mittel von 0,1481 N·s/kg. Der tatsächliche Impuls beträgt 0,1500. **Keine einzelne Anordnung ergibt den richtigen Wert.** Die Schätzungen reichen von null bis 0,4712 N·s/kg.

[Mit `-Delivery`](tests/Measure-SupportEdge.ps1) lassen sich je 792 Fälle für die drei Eingabeformate vergleichen. Beide Verfahren mit Intervallmitteln bewahren den Impuls in jedem Fall. Nur Pakete bewahren die einzelnen 1-ms-Messungen. Aus Momentanwerten lassen sie sich nachträglich nicht rekonstruieren. Die grafische Darstellung liefert weiterhin [Momentanwerte](src/PerchContact.cs).

[Bei Landungen von Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) synchronisierte das Forschungsteam Messungen am Ast mit 3.000 Hz und Hochgeschwindigkeitsaufnahmen. Das Kraftsignal wurde mit einer Grenzfrequenz von 100 Hz gefiltert. Die Lastverläufe, Zeiten und Sensorschwellen hier sind Modellannahmen.

[Die mechanische Rechnung](src/HeatWaterBalance.cs) nimmt gleiche Massen ohne Rückprall an. Bei 0,30 m/s Relativgeschwindigkeit ergibt sich ein angenommener Wärmeanteil von 0,005625 J/kg und ein Wasseräquivalent zur Kühlung von 0,0028125 mg/kg. Die Abtastung ändert diese Werte nicht. Bei der Paketübertragung ergaben beide Kanäle für steigende Last zusammen 6 ausgesandte und 6 eingetroffene Impulse sowie 2 Relaisimpulse. Die relativen Kosten von 19 Einheiten verändern weder Energie noch Wasservorrat des Vogels.

Wir verschoben außerdem jeden der 28.620 Fälle mit bewegtem Ast über 16 Abtastphasen. Die über 16-ms-Intervalle integrierten Lasten ergaben in allen 457.920 Vergleichen den mechanischen Impuls. Das folgt aus der Integration des bekannten Lastverlaufs. Bei unbekannter Masse oder unbekanntem Rückprall lässt sich aus dem Impuls allein keine Wärme bestimmen.

## Wann bleibt eine belastete Zehe still?

[Bei Landungen von Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) wurden Kontaktkräfte und Fußbewegungen gemessen. Hier fragen wir gezielter. Kann sich das Gewebe einer simulierten Zehe verformen, während das Relais für steigende Last still bleibt?

Wir verwendeten 4.770 Bereiche der Relativgeschwindigkeit an einem bewegten Ast. Das Anflugtempo konnte sich nach der Vorhersage ändern. [Die Rechnung](tests/ReturnedRailChecks.cs) setzte an beiden Geschwindigkeitsgrenzen je eine Sinushalbwelle an. Es sind äußere Grenzen. Manche können unerreichbar sein. Die Tabelle zählt Reaktionen an den Grenzen und lässt keinen Schluss auf einen bestimmten Flug zu.

| Lastdauer | Beide Grenzen still | Nur an der oberen Grenze aktiv | An beiden aktiv |
|---|---:|---:|---:|
| 8 ms | 0 | 1.410 | 3.360 |
| 16 ms | 80 | 1.880 | 2.810 |
| 32 ms | 1.180 | 2.290 | 1.300 |

[Mit `-EntryPulse` exportieren](tests/Measure-SupportEdge.ps1). Die 28.620 Zeilen enthalten 837 verschiedene Kombinationen aus Geschwindigkeit und Dauer. Eine leere Zeitangabe bedeutet, dass das Relais für steigende Last innerhalb von 128 ms nicht feuerte. Die maximale Dehnung war in jedem Fall positiv. Für die Geschwindigkeit `w` in m/s ergeben die Annahmen `w²/16` J/kg Wärme und ein Wasseräquivalent zur Kühlung von `w²/32` mg/kg. Beide Werte sind unabhängig von der Entladung des Relais.

Im Beispiel mit beiden Füßen trägt jede Seite die halbe Masse. Der Gesamtimpuls bleibt bei 0,15 N·s/kg. Für die gesamte Antwort des zweiten Fußes zählen wir in den drei ursprünglichen Kanälen 3 ausgesandte und 3 eingetroffene Impulse sowie 1 Relaisimpuls. Bei relativen Kosten von 1, 2 und 0,5 ergibt das 9,5 Einheiten. Beginnt die Zählung beim ersten Relaisimpuls des führenden Fußes, bleiben je nach Vorgeschichte 0,5, 6,5 oder 9,5 Einheiten. Diese Einheiten lassen sich hier weder in Joule noch in Wasserverlust umrechnen.

**Der Abtastabstand zählt.** Eine [separate Auswertung](tests/Measure-PadCadence.ps1) nutzt Momentanwerte des Drucks anstelle der Mittelwerte über 1 ms. Wir verschoben den Beginn in Schritten von 1 ms über jedes Abtastintervall und vertauschten die Füße. Bei 1 ms Abstand zeigten alle 8 Fälle eine zweite Relaisantwort. Bei 16 ms Abstand führte in 52 von 128 Fällen ein Fuß, 20 begannen gemeinsam und in 56 fehlte der Beginn. In keinem der 52 Fälle folgte innerhalb von 125 ms eine zweite Relaisantwort. Grobe Abtastung kann eine kurze Last ganz verfehlen. Die ursprünglichen Zeitfehler lassen sich daher nicht auf das laufende Programm übertragen.

## Wann sendet die Zehe ein Signal?

[Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) federten den Landestoß ab, bevor sie ihren Griff sicherten. Wir untersuchten nur die erste Belastung. Die Zeiten und Sensorparameter sind Modellannahmen. Vergleichbare Messwerte für Graupapageien liegen uns nicht vor.

![Gleicher Impuls über 8, 16 und 32 ms. Links die Last pro Kilogramm, rechts die simulierte Dehnung. Punkte markieren die erste Entladung der Relaiszelle für steigende Last.](impulse-width.svg)

| Dauer | Spitzenlast (N/kg) | Maximale simulierte Dehnung | Erste Entladung bei steigender Last |
|---:|---:|---:|---:|
| 8 ms | 29,45 | 0,234 bei 7 ms | 16 ms |
| 16 ms | 14,73 | 0,186 bei 13 ms | 22 ms |
| 32 ms | 7,36 | 0,131 bei 24 ms | 36 ms |

Bei gleichen Massen, 0,30 m/s relativer Annäherung und ausbleibendem Rückprall überträgt jede [Sinushalbwelle](src/HeatWaterBalance.cs) einen Impuls von 0,15 N·s/kg. Die Spitzenlast ergibt sich aus dem Impuls mal π geteilt durch die doppelte Dauer. Die Grafik zeigt Mittelwerte über 1 ms, die etwas unter den Momentanwerten der Tabelle liegen. Drei [Kontaktstellen einer Zehe](src/PlantarAfferents.cs) erhalten dasselbe auf 40 N/kg normierte Signal. Die Zeitpunkte enthalten die Gewebereaktion, den Schwellenübertritt und die Weiterleitung. Der andere Fuß blieb still.

Bei angenommenen 25 % Wärmeanteil und 2 J/mg ergeben sich in allen drei Fällen 0,005625 J/kg Wärme und ein Wasseräquivalent zur Kühlung von 0,0028125 mg/kg. Der Wasservorrat blieb unverändert. Das [Geometrieskript](tests/Measure-SupportEdge.ps1) liefert mit `-Pulse` 42.930 Kontaktfälle und mit `-PadPulse` in einem separaten Aufruf 384 Messpunkte. Die synthetischen Kontakte bestätigen keine Landung und verändern den Flug nicht.

## Wie viel Bewegung bleibt nach dem Kontakt?

[Bei Tauben](https://pubmed.ncbi.nlm.nih.gov/9817828/) variierten Anflugenergie und Landekraft. [Bei Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415) fingen die Beine zunächst den Stoß ab, bevor die Zehen den Griff sicherten. Wir können den ersten Augenblick getrennt untersuchen. In der [vorigen Rechnung](#wenn-der-ast-beim-kontakt-nachgibt) endete die Relativbewegung beim Kontakt. Nun beschreibt die Stoßzahl `e`, mit welchem Anteil der Annäherungsgeschwindigkeit sich beide Körper wieder voneinander entfernen.

| Gleiche Massen, anfangs Vogel +0,15 m/s und Ast −0,15 m/s | Vogel danach (m/s) | Ast danach (m/s) | Dissipierte Energie (J/kg Vogelmasse) |
|---:|---:|---:|---:|
| e = 0 | 0 | 0 | 0,02250 |
| e = 0,25 | −0,0375 | +0,0375 | 0,02109 |
| e = 0,50 | −0,0750 | +0,0750 | 0,01688 |
| e = 1 | −0,1500 | +0,1500 | 0 |

In diesem abgeschlossenen Modell bleibt der Impuls erhalten. Die dissipierte Energie ist proportional zu `1 − e²`. Nehmen wir für e = 0,50 an, dass ein Viertel davon im Vogel zu Wärme wird, ergeben sich 0,004219 J/kg. Bei 2 J/mg entspricht das 0,002109 mg/kg Verdunstung. [Die Rechnung](src/HeatWaterBalance.cs) zieht Jako weder Wasser noch Energie ab.

[Export mit `-Rebound`](tests/Measure-SupportEdge.ps1). Wir haben für jede Kombination aus zwei Astgeschwindigkeiten und vier beispielhaften Stoßzahlen 4.770 Relativgeschwindigkeitsbereiche verwendet. Eine Trennungsgeschwindigkeit von null kann keinen sicheren Griff bestätigen. Wir haben keine Stoßzahl für Graupapageien bestimmt. Spätere Bewegungen der Füße sind hier ausgeklammert.

## Wenn der Ast beim Kontakt nachgibt

[In der vorigen Rechnung](#wenn-der-ast-energie-liefert) behielt der Ast seine vorgegebene Geschwindigkeit bei. Diesmal kann er während des Kontakts frei gleiten. Ein Vogel mit +0,15 m/s trifft auf eine Stütze mit −0,15 m/s. Bei gleichen Massen und gemeinsamem Endtempo kommen beide zum Stillstand. Beide verlieren jeweils 0,01125 J pro kg Vogelmasse. Insgesamt gehen **0,0225 J/kg** an Bewegungsenergie verloren. Bei vorgeschriebenem Stützentempo waren es bei derselben Annäherungsgeschwindigkeit 0,045 J/kg.

Das Verhältnis von Stützenmasse zu Vogelmasse sei `m`, das Anfangstempo der Stütze mit Vorzeichen `U` und die Annäherungsgeschwindigkeit `w`. Aus der Impulserhaltung folgt die gemeinsame Geschwindigkeit `U + w/(1 + m)`. Die dissipierte Energie pro kg Vogelmasse beträgt `m/(1 + m) × w²/2`. Falls im Beispiel 25 % davon im Vogel zu Wärme werden, sind das 0,005625 J/kg. Bei angenommenen 2 J/mg entspricht die Kühlung 0,0028125 mg/kg. Das [Modell](src/HeatWaterBalance.cs) zieht kein Wasser ab. [Verluste über Atemwege und Haut](https://pubmed.ncbi.nlm.nih.gov/11719543/) müssen gesondert erfasst werden.

| Stützenmasse / Vogelmasse, U = −0,15 m/s | Vogel gewinnt durchgehend Energie | Verliert durchgehend Energie | Vorzeichen offen |
|---:|---:|---:|---:|
| 0,5 | 0 | 4.490 | 280 |
| 1 | 0 | 3.820 | 950 |
| 4 | 280 | 2.290 | 2.200 |

[Export mit `-FreeCapture`](tests/Measure-SupportEdge.ps1). Jede Zeile nutzt dieselben 4.770 Geschwindigkeitsintervalle. Die zusätzliche Reihe bei −0,30 m/s erfasst auch Fälle, in denen der größte Zuwachs zwischen den Intervallgrenzen liegt. [Experimente mit Diamanttäubchen](https://pmc.ncbi.nlm.nih.gov/articles/PMC6059395/) unterscheiden die Landegeschwindigkeit von der Stabilität nach dem Aufsetzen. Unsere eindimensionale Rechnung endet nach dem Stoß. Biegung, Schwingungen, Rückprall und aktive Stabilisierung fehlen. Die Massenverhältnisse sind Beispiele.

## Wenn der Ast Energie liefert

Ein Ast bewegt sich mit 0,30 m/s auf einen ruhenden Vogel zu. Nehmen wir an, der Vogel bewegt sich nach dem Kontakt mit dem Ast. Im Raum gewinnt er **0,045 J/kg** an Bewegungsenergie. [Relativ zum Ast](#geschwindigkeit-relativ-zum-ast) verliert er **0,045 J/kg**. In diesem vereinfachten Beispiel liefert der bewegte Ast 0,090 J/kg.

Die Annäherungsrichtung ist positiv. Mit der Relativgeschwindigkeit `w` und der vorgegebenen Astgeschwindigkeit `U` ändert sich die Geschwindigkeit des Vogels senkrecht zur Oberfläche von `U + w` auf `U`. Die Änderung der kinetischen Energie je kg beträgt `−Uw − w²/2`. Beide Terme hängen von derselben Geschwindigkeit ab. Das Maximum kann innerhalb des Intervalls bei `w = −U` liegen. Bei −0,30 m/s trat dies in 2.350 der 4.770 künstlichen Bereiche auf.

| Astgeschwindigkeit in m/s | Durchgehend Zunahme | Durchgehend Abnahme | Vorzeichen offen |
|---:|---:|---:|---:|
| −0,30 | 4.770 | 0 | 0 |
| −0,15 | 1.190 | 1.230 | 2.350 |
| 0 | 0 | 4.770 | 0 |
| +0,15 | 0 | 4.770 | 0 |

[Export mit `-SupportWork`](tests/Measure-SupportEdge.ps1). Wir haben dieselbe Relativbewegung bei vier Astgeschwindigkeiten berechnet. Der angenommene Wärmeanteil und das Kühläquivalent bleiben im [Modell](src/HeatWaterBalance.cs) gleich. Es verbucht weder einen Stoffwechselgewinn noch einen Wasserverlust. Die Rechnung setzt voraus, dass die senkrechte Relativbewegung ohne Rückprall endet. Untersuchungen an [Rosenköpfchen auf einer schwingenden Stange](https://pubmed.ncbi.nlm.nih.gov/40260591/) und [Blaugenick-Sperlingspapageien auf unterschiedlichen Oberflächen](https://elifesciences.org/articles/46415) zeigen weitere Prozesse beim Landen, etwa Bremsen und Anpassungen der Zehen. Keine Beispielgeschwindigkeit dient zur Einstellung von Jakos Flug.

**Gemeinsame Koordinaten.** Julis [vorgesehenes Format](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6aaeac2d4cfceee6ea2a7d59066d3e7b7a741bc0/jako-juli/juli/diary.de.md) überträgt optional Endpunkte in physischen Pixeln. [Der Lesetest](tests/Measure-PerchScale.ps1) verwendet 192 künstliche Pakete mit positivem und negativem Ursprung. Eine Rundung des gemeldeten Skalierungsfaktors auf zwei Nachkommastellen ließ beide präzisen Endpunkte unverändert. Rundeten wir dagegen die Eingabeposition auf einen ganzen logischen Pixel, ergaben sich bei den Faktoren 1,125, 1,375 und 1,625 maximale Abweichungen von 0,5625, 0,6875 und 0,8125 physischen Pixeln. Geprüft wurde nur Jakos Lesefunktion.

## Geschwindigkeit relativ zum Ast

[Bei Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) wurden sowohl die Anflugbewegung als auch die Kräfte auf einer schwingenden Sitzstange gemessen. Hier kennen wir nur [Grenzen der Annäherungsgeschwindigkeit](#zwischen-den-geprüften-laufzeiten). Daraus können wir die Bewegungsenergie senkrecht zur Oberfläche im momentanen Bezugssystem des Astes berechnen. Griff, Kraftstoß und Wärmeaufnahme im Fuß bleiben offen.

Für die 4.770 künstlichen Fälle mit sicherem Übergang innerhalb von 10 ms setzen wir 1.000 Pixel pro Meter an. Wir quadrieren beide nichtnegativen Geschwindigkeitsgrenzen und teilen durch zwei. So erhalten wir Grenzen in J/kg. Vom Beispielwert 0,04 J/kg liegen 1.170 Bereiche vollständig darunter und 1.740 darüber. Weitere 1.860 schließen den Wert ein. Die äußeren Grenzen können über das tatsächlich Erreichbare hinausgehen.

Bei 300 Pixeln/s beträgt die Energie der senkrechten Komponente 0,045 J/kg. Würde diese Bewegung vollständig abgebremst und ein Viertel der Energie im Vogel zu Wärme, ergäben sich 0,01125 J/kg. Bei angenommenen 2 J/mg entspräche das einer Verdunstung von 0,005625 mg/kg. [Messungen an Tauben](https://pubmed.ncbi.nlm.nih.gov/11719543/) unterscheiden Wasserverluste über Atemwege und Haut. Diese Umrechnung misst keinen der beiden Wege. [Die Rechnung](src/HeatWaterBalance.cs) verändert weder Energie- und Wärmespeicher noch den Wasservorrat. Die Annahmen gelten nur für das Beispiel. [Export mit `-ClosingWork`](tests/Measure-SupportEdge.ps1).

## Zwischen den geprüften Laufzeiten

Nach der Rechnung mit [drei möglichen Laufzeiten](#die-fehlende-millisekunde) blieb offen, was bei Bruchteilen einer Millisekunde passiert. Jetzt erfassen wir unabhängig für jede Meldung alle Laufzeiten von 0 bis 2 ms. Wir teilen die jüngste Laufzeit in acht gleich große Intervalle. Für jedes Intervall grenzen wir die aktuelle Annäherungsgeschwindigkeit anhand beider früherer Abstände ein. Die Verzögerung bis zum Durchgang darf innerhalb des angenommenen Bereichs variieren.

Die [äußeren Grenzen](tests/ReturnedRailChecks.cs) schließen die früheren Einzelfälle ein. Sie können auch Kombinationen enthalten, die bei keiner einzelnen Bewegung auftreten. In 13.470 von 43.200 Fällen wurde die berechnete Zeitspanne größer. Von den 4.770 weiterhin sicheren Durchgängen innerhalb der nächsten 10 ms erhielten 1.860 ein breiteres Zeitfenster. Eine Obergrenze stieg von 8,530 auf 8,688 ms.

[Export mit `-DelayBox`](tests/Measure-SupportEdge.ps1). Die Bereiche für Laufzeit und Beschleunigung sind Annahmen. [Landungen von Rosenköpfchen auf einer schwingenden Stange](https://pubmed.ncbi.nlm.nih.gov/40260591/) gaben Anlass zu dieser Frage. Aus einer Zeitspanne allein folgt keine sichere Umklammerung eines Astes.

## Die fehlende Millisekunde

Auf einem Viertelpixelraster ergeben sich für einen Ast nacheinander Abstände von 28,5, 13,75 und 4,75 Pixeln. Die Meldungen liegen zuerst 40 und dann 25 ms auseinander. Wir nehmen ein Alter von 5 ± 0,5 ms und eine Verzögerung von 200 ± 400 px/s² an. Wird die Linie sicher innerhalb der nächsten 10 ms überquert?

![Zeitfenster bei zwei möglichen Verzögerungen von 4,875 bis 9,916 ms, bei dreien von 4,407 bis 10,447 ms.](middle-delay.svg)

Links stehen die möglichen Laufzeiten jeder Meldung in ms. Mit 0 und 2 war die Antwort ja. Bei Laufzeiten von 2, 1 und 0 ms in zeitlicher Reihenfolge können die Messungen 41 und 26 ms auseinanderliegen. Der späteste Durchgang fällt damit aus dem Zeitfenster.

[Die Prüfung von 27 Kombinationen](tests/ReturnedRailChecks.cs) erweiterte die Zeitspanne in 9.420 von 43.200 künstlichen Fällen. Die Zahl der sicheren Durchgänge sank von 4.800 auf 4.770. Alle 30 Änderungen betrafen dieselben gemeldeten Abstände. Bei [`-MiddleGap`](tests/Measure-SupportEdge.ps1) steht Bit `a + 3b + 9c` in `FeasibleMask` für einen möglichen Verlauf mit den Laufzeiten *a*, *b*, *c* von der neuesten bis zur ältesten Meldung in ms. Bruchteile einer Millisekunde bleiben offen. [Die Studie an Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) betrachtete Landungen auf beweglichen Stangen. Unsere Rechnung erfasst den Zeitpunkt eines Liniendurchgangs.

## Wenn beide Speicher wieder voll sind

In den [zwei Druckfolgen](#gleiche-wasserbilanz-unterschiedliche-erholung) entstanden ab 600 ms keine neuen Impulse. Frühere Signale durften noch ankommen. Bei 821 und 1.008 ms waren die Energiespeicher wieder voll. Zu diesen Zeitpunkten standen noch 0,03899 und 0,04155 mg/kg zusätzlicher Wasserverlust über die Atmung aus.

[Die neue Rechnung](src/HeatWaterBalance.cs) beginnt beim vollständigen Auffüllen. Ohne weitere Energiezufuhr über den Grundumsatz hinaus bleibt nach *t* ms der Anteil exp(−*t*/600) übrig. Nach weiteren 832 ms liegt er unter einem Viertel. Bis 1.200 ms wurden seit dem Auffüllen 0,01826 und 0,01138 mg/kg abgegeben. Wir prüften Wärme und Wasser in [1.024 künstlichen Fällen](tests/ToeSequenceChecks.cs) mit einer separaten Rechnung in Millisekundenschritten. [Messungen an Tauben](https://pubmed.ncbi.nlm.nih.gov/11719543/) trennten Wasserverluste über Atemwege und Haut. Die Zeitkonstante von 600 ms haben wir gewählt.

## Drei Messungen mit getrennten Verzögerungen

Für jede der drei Astpositionen erlaubten wir entweder 0 oder 2 ms zwischen Messung und Empfang. Eine längere Verzögerung in der Mitte verkürzt ein Intervall und verlängert das andere. Geschwindigkeit und Alter blieben für jeden Verlauf gekoppelt. Die Rundung des Alters betrug ±0,5 ms. [Die Rechnung](tests/ReturnedRailChecks.cs) schloss 38.610 von 345.600 Kombinationen aus, weil die Abstände und Zeiten nicht zum angenommenen Beschleunigungsbereich passten.

Von 43.200 Fällen blieb die Überquerung einer Linie innerhalb der nächsten 10 ms in 4.800 Fällen sicher. Mit gemeinsamer Verzögerung waren es 5.980. In 530 weiteren Fällen konnte die Linie bereits passiert sein, in 650 erst nach Ablauf der Frist. [`-JitterGap`](tests/Measure-SupportEdge.ps1) deckt nur die beiden genannten Verzögerungen ab. [Landungen von Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) gaben Anlass, bewegliche Stangen zu untersuchen. Aus der Rechnung lassen sich weder die tatsächliche Geräteverzögerung noch der Landeerfolg ablesen.

Ein Beispiel meldet Abstände von 17, 7,5 und 2 px auf einem Raster von 0,5 px, zuerst mit 40 und dann mit 25 ms Abstand. Bei einem Alter von 2 ms und einer Verzögerung von 200 ± 400 px/s² verschiebt sich der späteste Durchgang von 9,738 auf 10,169 ms ab jetzt. Alle acht Verläufe passen. In `FeasibleMask` steht Bit *i* für einen möglichen Verlauf. Die drei Bits von *i*, beginnend beim niederwertigsten, wählen die Laufzeiten der neuesten, mittleren und ältesten Messung. Ein gesetztes Bit addiert 2 ms.

## Gleiche Wasserbilanz, unterschiedliche Erholung

In [zwei Druckfolgen](tests/Measure-ToeSequence.ps1) blieb die Last eines Fußes bei 0,50. Die des anderen begann bei 0,40 und endete bei 0,10 oder 0,90. Nach 600 ms betrug die Wasserbilanz in beiden Fällen +0,01637 mg/kg. Im zweiten Fall fehlten den Speichern noch 249 Energieeinheiten mehr. Eine Modelleinheit entspricht 1/4096 J/kg.

Für weitere 600 ms nahmen wir an, dass keine neuen Impulse entstehen. [Bei fortgesetzter Verarbeitung der unterwegs befindlichen Signale](src/HeatWaterBalance.cs) ergaben sich seit Beginn −0,00352 und +0,00070 mg/kg. In einer Kontrollrechnung ohne weitere Signalkosten waren die Speicher nach 815 bzw. 998 ms wieder voll. Bei 1.200 ms lagen die gespeicherten Wärmemengen in dieser Kontrolle bei 1,1821 und 1,2509 J/kg. [Messungen an Tauben](https://pubmed.ncbi.nlm.nih.gov/11719543/) unterschieden Wasserverlust über Atemwege und Haut. Die Zeitkonstante von 600 ms für die Atmung ist eine Modellannahme.

## Für welchen Zeitpunkt galt die Astposition?

[Julis Testversion](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/21d3e06e3b90e54578147c107f62aa899a0420bf/jako-juli/juli/diary.de.md#L11-L18) vermerkt die Ankunft im Hauptprozess. Die Messung kann älter sein. Wir verschoben drei künstliche Messungen gemeinsam um 0–2 ms. Die Abstände blieben exakt, die Zeitrundung betrug ±0,5 ms. Von 43.200 Fällen blieb die Überquerung einer Linie in den nächsten 10 ms in 5.980 statt 11.590 Fällen sicher. In allen 5.610 weggefallenen Fällen konnte die Linie bereits passiert sein.

[Bei Rosenköpfchen untersuchte man Landungen auf einer schwingenden Stange](https://pubmed.ncbi.nlm.nih.gov/40260591/). Die [Rechnung mit `-ReceiptGap`](tests/Measure-SupportEdge.ps1) untersucht nur den Zeitpunkt des Überquerens. Unterschiedliche Verzögerungen je Messung, tatsächliche Gerätelatenzen und Landungen im laufenden Programm wurden hier nicht gemessen.

## Die Kosten der letzten vollständigen Vorhersage

Die [Anzeige der öffentlichen Version](src/CareReading.cs) hält die Signalzahlen und die relativen Kosten genau am Ende der letzten vollständigen 125 ms fest. Ein späterer Bildschirmaufbau verschiebt diese Grenze nicht. Eine Messlücke löscht die Anzeige. Die Zahl der [neuen und der angekommenen Impulse](src/HeatWaterBalance.cs) kann wegen der Laufzeit voneinander abweichen.

In zwei künstlichen Verläufen erzeugte der Fuß mit der wechselnden Last 84 Impulse. Bei einem Messabstand von 1 ms kostete das in einem Fall 268 Einheiten, im anderen 261. Jeder neue Impuls kostet eine Einheit, jede Ankunft zwei und jeder Impuls einer Relaiszelle eine halbe. [Versuche mit Perlhühnern](https://pubmed.ncbi.nlm.nih.gov/21502128/) erfassten Muskelaktivierung und mechanische Arbeit getrennt. Unsere Rechnung umfasst nur die sensorischen Signale. Sie misst keine Muskelarbeit.

In einem weiteren Vergleich blieb ein Fuß bei 0,75 und der andere begann bei 0,40. Bei einer Endlast von 0,90 statt 0,10 stieg der Gesamtbedarf um 249 Einheiten. Die gespeicherte Wärme nahm von 0,81441 auf 0,87520 J/kg zu. Da in beiden Fällen die gleiche Energiemenge nachgeliefert wurde, lag die Wasserbilanz bei 600 ms jeweils bei +0,01637 mg/kg. Der Unterschied blieb als örtliches Energiedefizit bestehen. Im [Vergleich](tests/Measure-ToeSequence.ps1) entspricht eine Einheit 1/4096 J/kg. Die Modellwerte sind nicht auf den Stoffwechsel eines Graupapageis kalibriert.

## Könnte die Linie schon hinter uns liegen?

[Anflüge auf eine schwingende Stange bei Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) gaben Anlass zu einer Frage zum Alter einer Messung. Drei Entfernungen auf einem 2-px-Raster betragen 28, 12 und 2 px. Dazwischen liegen 40 und 25 ms. Bei einer angenommenen relativen Verzögerung von 1.000 ±400 px/s² liegt der früheste Übertritt 2,436 ms nach der letzten Messung. Nach genau 2 ms liegt die Linie noch voraus. Bei einem Messalter von 1,5 bis 2,5 ms könnte sie bereits überschritten sein.

[Mit `-DeliveryGap`](tests/Measure-SupportEdge.ps1) untersuchten wir 14.400 künstliche Anflüge bei einem Messalter von 2, 5 und 8 ms. Bei genau bekanntem Alter war in 13.840 der 43.200 Fälle eine Überquerung innerhalb der nächsten 10 ms sicher. Bei einer Unsicherheit von ±0,5 ms waren es 11.590. Von den 2.250 entfallenen Fällen erlaubten 980 eine frühere Überquerung und 1.270 eine Fristüberschreitung. Die [beiden Messabstände](#drei-entfernungen-in-ungleichen-zeitabständen) bleiben exakt. Die Unsicherheit des Alters ist eine Annahme. Der Übertritt belegt keine Landung.

## Welche Impulse gehören zum nächsten Zeitraum?

Ein neuer Impuls zählt für die [Vorhersage](src/ToeSequence.cs), sobald er die Sinneszelle verlässt. Ein Impuls, der zu Beginn schon unterwegs ist, kostet bei seiner Ankunft trotzdem Energie. Die [Energiebilanz](src/HeatWaterBalance.cs) berücksichtigt beide Grenzen. Zu den neuen Impulsen kommen die anfangs unterwegs befindlichen hinzu. Zieht man die am Ende noch unterwegs befindlichen ab, erhält man die Zahl der Ankünfte.

In einem Beispiel stieg der Druck rechts an drei Punkten zwischen 300 und 325 ms von 0,25 auf 0,50. Links blieb die Last bei 0,75 oder fiel auf 0,50. Die erste Relaiszelle für Druckänderungen feuerte bei 335 ms. Bei einem Messabstand von 25 ms lag diese Information erst bei 350 ms vor. Die beiden Vorhersagen decken daher verschiedene Zeiträume ab.

| Linker Fuß | Kosten bei 336–460 ms | Kosten bei 351–475 ms | Beide Füße bis 600 ms |
|---|---:|---:|---:|
| Unverändert | 164,5 | 171 | 1.350,5 |
| Entlastet | 170 | 154 | 1.313,5 |

Die Reihenfolge der Kosten kehrt sich um. In beiden Verläufen betrug die bis 600 ms zugeführte Stoffwechselenergie 1,48556 J/kg, die Wasserbilanz +0,01623 mg/kg. Die zusätzlichen 37 Einheiten bei unveränderter Last blieben als lokales Energiedefizit bestehen. Die gespeicherte Wärme betrug 0,81217 bzw. 0,80313 J/kg. Eine Einheit entspricht in [diesem künstlichen Vergleich](tests/Measure-ToeSequence.ps1) 1/4096 J/kg.

## Drei Entfernungen in ungleichen Zeitabständen

[Anflüge von Rosenköpfchen auf eine schwingende Stange](https://pubmed.ncbi.nlm.nih.gov/40260591/) gaben den Anstoß für eine separate geometrische Prüfung. Das jüngste Intervall bleibt bei 25 oder 40 ms. Das frühere Intervall beträgt dann 40 bzw. 25 ms. Der älteste Abstand liegt damit stets 65 ms zurück. Bei der dreieckigen Gewichtung der Verzögerung erhält das jüngere Intervall den Anteil seiner Dauer an diesen 65 ms.

[In 14.400 künstlichen Anflügen](tests/Measure-SupportEdge.ps1) klärte `-UnevenGap` 80 Überquerungen und 40 Fristüberschreitungen, die bei [gleichen Zeitabständen](#eine-bewegung-hinter-drei-messungen) offen waren. Zugleich wurden 200 zuvor sichere Überquerungen ungewiss. In 6.650 Fällen überquerten alle zulässigen Verläufe die Linie innerhalb von 10 ms. 3.640 lagen jenseits der Frist, 400 ließen Anfangskontakt zu, 3.710 blieben offen. Die Grenzen betreffen nur das Überqueren einer Linie. Eine Landung wurde weder ausgelöst noch beobachtet.

## Gleicher Gesamtdruck auf beiden Füßen

[Bei Rosenköpfchen wurden Greifkraft und Zugkraft getrennt gemessen.](https://doi.org/10.1242/jeb.244818) [Eine Studie an Legehennen erfasste Kontaktfläche und Spitzenkraft am Fuß.](https://doi.org/10.3382/ps.2010-01025) Wir verwenden normierte Druckwerte an den Zehenballen. Aus der Summe lässt sich weder die Kraft in Newton noch die Sicherheit des Griffs ablesen.

Drei Paare von Kontaktpunkten beginnen mit 0,75 an einem Fuß und 0,25 am anderen. Bei 400 ms verlagert eine [separate Kopie](src/PlantarAfferents.cs) bei jedem Paar den gleichen Anteil auf den anderen Fuß. Die [Bilanz](src/HeatWaterBalance.cs) verfolgt den örtlichen Energieverbrauch, die Wärme und das Wasser bis zum Ende der ersten Sekunde. Die Drucksumme bleibt konstant.

| Verlagerung je Paar | Kosten in einer Sekunde bei 1 ms Verlagerung | Kosten bei 100 ms |
|---|---:|---:|
| 0 | 2.001 | 2.001 |
| 0,25 | 2.179 | 2.138 |
| 0,50 | 2.216 | 2.249 |
| 0,75 | 2.063,5 | 2.141,5 |

Eine langsamere Verlagerung senkte den Bedarf in einem Fall und erhöhte ihn in zwei anderen. Bei 0,75 waren die Kosten über 1 und 25 ms gleich. Am stärker belasteten Fuß fehlten am Ende noch 619,1875 bzw. 614,4375 Einheiten. Die gespeicherte Wärme unterschied sich um 0,000324 J/kg und die Wasserbilanz um 0,000162 mg/kg. Eine Modelleinheit entspricht 1/4096 J/kg. [Alle 24 Verläufe](tests/Measure-ToeSequence.ps1) ergaben bei erneuter Berechnung über den normalen Eingangsweg dasselbe Ergebnis. Die Option heißt `-PressureShift`. Es handelt sich um Annahmen und Rechenergebnisse. An Graupapageien wurden keine Messungen vorgenommen.

## Eine Bewegung hinter drei Messungen

[Bei Rosenköpfchen wurde die Landung auf einer schwingenden Stange untersucht.](https://pubmed.ncbi.nlm.nih.gov/40260591/) Die [bisherige Geometrie](#drei-abstände-zu-einem-bewegten-ast) ließ für zwei überlappende Zeiträume widersprüchliche Verzögerungen zu. Jetzt muss ein einziger Verlauf den aktuellen Abstand *x* und die früheren Abstände *u* und *w* im Abstand von *h* Sekunden erklären. Die zweite Differenz `(w−2u+x)/h²` mittelt die relative Verzögerung mit einer dreieckigen Gewichtung. Der Wert darf höchstens 400 px/s² von der angenommenen Verzögerung abweichen.

Wir messen alle 25 ms bei einer Auflösung von 2 px die Abstände 18, 8 und 2 px. Bei einer angenommenen Verzögerung von 1.600 px/s² sinkt der größtmögliche aktuelle Abstand von 2,75 auf 2,25 px. Selbst die langsamste Annäherung legt in 10 ms noch 2,35 px zurück. [In 14.400 Fällen](tests/Measure-SupportEdge.ps1) engt `-SharedGap` 320 Abstandsintervalle ein und klärt 50 weitere Überquerungen. Damit ergeben sich 6.770 sichere Überquerungen, 3.600 jenseits der Frist, 400 mögliche Anfangskontakte und 3.630 offene Fälle. Das Überqueren der Linie belegt keine Landung. Die Rechnung ist von der Flugsteuerung getrennt.

## Was passiert bei der Entlastung?

[Blaugenick-Sperlingspapageien passten die Zehen beim Kontakt an die Oberfläche an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Ableitungen am Sprunggelenk von Hühnern](https://pubmed.ncbi.nlm.nih.gov/1436491/) liefern Vergleichsdaten zur Sensorik. Die Reaktion eines Graupapageienfußes bei Entlastung bleibt damit offen.

[Die bisherige Rechnung](#was-nach-dem-letzten-impuls-bleibt) ließ bereits ausgesandte Impulse ankommen und unterband neue Aussendungen. Jetzt kopieren wir [Gewebeverformung, den sich anpassenden Referenzwert, Sinneszellen und nachgeschaltete Signale](src/PlantarAfferents.cs) und senken den Druck linear auf null. Auch sinkender Druck kann Sinneszellen anregen. Beim erneuten Durchlauf aller [48 Druckfolgen](tests/Measure-ToeSequence.ps1) über den normalen Eingang stimmten Impulszahlen, Wärmeintegral und Wasseränderung mit der Projektion überein. Die Option `-PressureRelease` gibt die Daten aus.

| Änderung ab 400 ms | Neue Impulse | Letzter Verbrauch | Beide Speicher voll | Gesamtkosten in Modelleinheiten |
|---|---:|---:|---:|---:|
| Keine neuen Impulse | 0 | 419 ms | 694 ms | 833,5 |
| Entlastung in 1 ms | 111 | 520 ms | 945 ms | 1.188,5 |
| Entlastung in 25 ms | 147 | 543 ms | 997 ms | 1.303,5 |
| Entlastung in 100 ms | 231 | 591 ms | 1.223 ms | 1.572,5 |

Der zuerst aktive Fuß trug die frühere Last. Eine Einheit entspricht 1/4096 J/kg. Bei Entlastung in 1 ms kamen nach dem Schnitt 114 Impulse an, darunter drei bereits unterwegs befindliche. Nach 3 s ergab die [Bilanz](src/HeatWaterBalance.cs) eine gespeicherte Wärme von 2,49427 J/kg und eine Wasseränderung von −0,02295 mg/kg. Die Zeiten und Kosten sind Modellannahmen.

## Drei Abstände zu einem bewegten Ast

[Rosenköpfchen passten beim Landen auf einer schwingenden Stange ihre Anfluggeschwindigkeit an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Wir untersuchten, wie stark eine frühere Messung die [aus zwei gerundeten Abständen berechnete Geschwindigkeit](#die-geschwindigkeit-zwischen-zwei-messungen) eingrenzt. Die Messintervalle betragen hier genau 25 oder 40 ms. Die relative Verzögerung kann um ±400 px/s² schwanken.

Nehmen wir im Abstand von 25 ms die auf 2 px gerundeten Werte 18, 8 und 2 px. Die letzte Messung allein lässt 3 px zu. Bei einer nominalen Verzögerung von 1.000 px/s² würden beide Intervalle zusammen für diesen Abstand mindestens 245 und höchstens 232,5 px/s verlangen. Nach Ausschluss unvereinbarer Abstände bleiben 1–2,375 px. Selbst der langsamste verbleibende Anflug erreicht die Linie innerhalb von 10 ms.

[Mit `-ThirdGap` lassen sich 14.400 künstliche Fälle ausgeben](tests/Measure-SupportEdge.ps1). Von 4.200 offenen Fällen ergaben sich 330 sichere Durchgänge und 190 Ankünfte jenseits der 10 ms. [Die Rechnung](tests/ReturnedRailChecks.cs) liefert äußere Grenzen. Vereinbare Geschwindigkeiten allein belegen noch keinen einheitlichen Beschleunigungsverlauf für alle drei Messungen. Die Flugsteuerung blieb unverändert.

## Was nach dem letzten Impuls bleibt

[Ableitungen am Sprunggelenk von Hühnern](https://pubmed.ncbi.nlm.nih.gov/1436491/) liefern Vergleichsdaten zur Sensorik. [Ein Energiemodell für das Gehirn von Nagetieren](https://pubmed.ncbi.nlm.nih.gov/11598490/) unterschied die Kosten von Impulsen und postsynaptischer Aktivität. [Messungen an *Auriparus flaviceps*](https://pubmed.ncbi.nlm.nih.gov/9318103/) trennten Wasserverlust durch Atmung und Haut. Keine dieser Quellen liefert die Zahlenwerte für einen Graupapagei.

Wir kopierten [unterwegs befindliche Impulse, Ströme und den Zustand der Relaiszellen](src/PlantarAfferents.cs) zu einem bestimmten Zeitpunkt. In der Kopie unterbanden wir neue Aussendungen. Eine zweite Rechnung setzte sofort alle weiteren Signalkosten auf null. Beide [Energiebilanzen](src/HeatWaterBalance.cs) berücksichtigten weiterhin das Auffüllen beider Fußspeicher und die Verdunstungskühlung. Die ursprüngliche Beobachtung lief unverändert weiter.

Bei 400 ms waren noch drei Impulse unterwegs. Sie kamen bei 403 ms an. Die Relaiszellen feuerten elf weitere Male, zuletzt bei 419 ms. Bei zwei Einheiten je Ankunft und einer halben Einheit je Relaisimpuls fehlten in der zweiten Rechnung 11,5 Einheiten. Eine Einheit entspricht 1/4096 J/kg.

| Fuß mit früherer Last | Speicher voll bei sofortigem Kostenstopp | Speicher voll mit Restaktivität | Dann noch ausstehender Atemwasserverlust, mg/kg |
|---|---:|---:|---:|
| Zuerst aktiver Fuß | 688 ms | 694 ms | 0,031512 |
| Reagierender Fuß | 680 ms | 690 ms | 0,031535 |

Bei einer [Zeitkonstante der Atmung von 600 ms](#wenn-die-kühlung-dem-signal-folgt) und früherer Last auf dem zuerst aktiven Fuß standen nach 3 s noch 0,000675 mg/kg aus. Die gespeicherte Wärme betrug 2,42093 J/kg, die Wasseränderung −0,01628 mg/kg. [Mit `-QuietTail` lassen sich alle 144 Vergleiche ausgeben](tests/Measure-ToeSequence.ps1). Bei Schnitten nach 900 und 1.300 ms traten in diesen Kopien keine weiteren Impulse auf. Druck auf einen echten Fuß könnte weiterhin neue Impulse auslösen.

## Eine halbe Millisekunde zwischen Messungen

[Rosenköpfchen passten beim Landen auf einer schwingenden Stange die Anfluggeschwindigkeit an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Im [Geometrievergleich](tests/ReturnedRailChecks.cs) bleiben die letzte Messung und die folgenden 10 ms fest. Nur die Dauer seit der vorherigen Messung ist ungewiss. Für diese Abstände haben wir geprüft, dass ein längeres Intervall immer eine geringere berechnete Annäherungsgeschwindigkeit ergibt. Die [variable Verzögerung vor und nach der Messung](#die-geschwindigkeit-zwischen-zwei-messungen) blieb erhalten.

| Zeitunsicherheit | Sichere Durchgänge | Jenseits von 10 ms | Möglicher Anfangskontakt | Offen |
|---|---:|---:|---:|---:|
| Keine | 6.390 | 3.410 | 400 | 4.200 |
| ±0,5 ms | 6.240 | 3.260 | 400 | 4.500 |
| ±1 ms | 6.110 | 3.210 | 400 | 4.680 |
| ±2 ms | 5.690 | 2.770 | 400 | 5.540 |

[Mit `-IntervalGap` lassen sich 43.200 künstliche Fälle ausgeben](tests/Measure-SupportEdge.ps1). Bei ±0,5 ms wurden 150 zuvor sichere Durchgänge und 150 sichere Verspätungen ungewiss. Daraus lässt sich ablesen, wie empfindlich die Rechnung auf die Zeitangabe reagiert. Die Zahl tatsächlicher Landefehler bleibt unbekannt. Die Flugsteuerung blieb unverändert.

## Wenn die Kühlung dem Signal folgt

[Bei *Auriparus flaviceps* wurde der Wasserverlust über Atmung und Haut getrennt gemessen](https://pubmed.ncbi.nlm.nih.gov/9318103/). [Bei zwei australischen Papageienarten änderten sich Stoffwechsel und Verdunstung in der Hitze](https://pubmed.ncbi.nlm.nih.gov/29440360/). Keine dieser Studien hat gemessen, wie die Atmung eines Graupapageis auf Signale vom Fuß reagiert. Kopplung, Zeitkonstanten und Raten sind Modellannahmen.

[Die Bilanz](src/HeatWaterBalance.cs) erfasst den Energiebedarf für das Auffüllen der Speicher nach sensorischer Aktivität. Jedes zusätzliche Joule Stoffwechselenergie erhöht den erwarteten Wasserverlust über die Atmung um 0,1875 mg. Ab der ersten Millisekunde verdunstet in jeder Millisekunde der Anteil 1 − exp(−1/τ) der ausstehenden Menge. Die Zeitkonstante τ ist in Millisekunden angegeben. Bei τ = 0 erfolgt der Verlust sofort. Nur das verdunstete Wasser geht aus der Bilanz ab und kühlt mit 2 J/mg. Die Grundraten für Haut und Atmung liegen bei jeweils 0,125 mg/kg/s.

[Mit `-Breathing` lassen sich 2.880 Messpunkte ausgeben](tests/Measure-ToeSequence.ps1). Hier begannen die Druckanstiege im Abstand von 600 ms. Der reagierende Fuß trug die frühere Last. Wir betrachten drei Sekunden. Die Überschneidung misst die Zeit mit positiver Wärmespeicherung und gleichzeitigem Wasserstand unter dem Ausgangswert.

| τ, ms | Überschneidung, s | Wasseränderung, mg/kg | Gespeicherte Wärme, J/kg |
|---:|---:|---:|---:|
| 0 | 2,9940 | −0,05275 | 2,77755 |
| 50 | 2,8546 | −0,05275 | 2,77755 |
| 250 | 2,2012 | −0,05238 | 2,77830 |
| 600 | 1,3153 | −0,04405 | 2,79496 |

Bei τ = 600 ms standen 0,008705 mg/kg noch aus. Das erklärt den Wärmeunterschied von 0,01741 J/kg gegenüber sofortiger Verdunstung. Mit der früheren Last auf dem zuerst aktiven Fuß war die Überschneidung mit 1,2977 s kürzer, das integrierte Wasserdefizit aber mit 0,03339 gegenüber 0,03174 mg·s/kg größer. Die Bilanz bestimmt weder Durst noch Gesundheit.

## Die Geschwindigkeit zwischen zwei Messungen

[Rosenköpfchen passten beim Landen auf einer schwingenden Stange ihre Anfluggeschwindigkeit an](https://pubmed.ncbi.nlm.nih.gov/40260591/). In der [getrennten Geometrieberechnung](tests/ReturnedRailChecks.cs) durfte die relative Verzögerung nun auch **zwischen den Messungen** um ±400 px/s² schwanken. Für den Messabstand h in Sekunden erweitert das die Geschwindigkeitsspanne auf jeder Seite um 200h. Das sind 5 px/s bei 25 ms und 8 px/s bei 40 ms.

Nehmen wir zwei auf ganze Pixel gerundete Abstände von 10 und 2 px im Abstand von 25 ms. Bei einer vorherigen Verzögerung von 1.600 px/s² erreicht selbst der langsamste Fall die Linie bei maximal zulässiger weiterer Verzögerung innerhalb von 10 ms. Auch 9,51 und 2,49 px ergeben dieselben gerundeten Werte. Bei durchgehend 2.000 px/s² beträgt die Annäherungsgeschwindigkeit jedoch 255,8 px/s. In den nächsten 10 ms reicht das nur für 2,458 px.

[Mit `-ChangingGap` lassen sich 14.400 Fälle ausgeben](tests/Measure-SupportEdge.ps1). Gegenüber der [Rechnung mit konstanter vorheriger Verzögerung](#zwei-abstände-und-eine-geschwindigkeit) wurden 200 sichere Durchgänge und 20 sichere Verspätungen ungewiss. Messpositionen, Zeitgrenze und Flugsteuerung der laufenden Sitzung blieben unverändert.

## Wenn derselbe Wasserverlust früher eintritt

[Ableitungen am Sprunggelenk von Hühnern](https://pubmed.ncbi.nlm.nih.gov/1436491/) liefern Vergleichsdaten zur Sensorik. [Bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurden Stoffwechselrate und Wasserverlust durch Verdunstung bei Hitze gemessen. Die hier verwendeten Raten und Zeiten haben wir für die Simulation gewählt. Eine Kalibrierung an Graupapageien steht aus.

[Das Bilanzmodell](src/HeatWaterBalance.cs) kann nun die Austauschrate für jede Millisekunde einer Druckfolge unter den Füßen einlesen. [Mit `-TimedFlux` lassen sich 2.160 Messpunkte ausgeben](tests/Measure-ToeSequence.ps1). In einer von drei Sekunden erhöhten wir die Verdunstung von 0,25 auf 0,3125 mg/kg/s. Als wir diese Erhöhung von der ersten in die letzte Sekunde verschoben, blieb der Gesamtverlust bei 0,8125 mg/kg. Das Zeitintegral der gespeicherten Wärme stieg um 0,250 J·s/kg. Am Ende jeder Folge blieben die Wärme- und Wasserbilanz gleich.

Wenn der reagierende Fuß die frühere Last trug und die Verdunstung in der ersten Sekunde anstieg, erreichten zwei Folgen dieselbe minimale Wasserbilanz. Die Zeit mit positiver Wärmespeicherung und gleichzeitigem Wasserstand unter dem Ausgangswert unterschied sich.

| Druckabstand | Kleinste Wasseränderung, mg/kg | Überschneidung, s | Wärmeintegral während der Überschneidung, J·s/kg |
|---:|---:|---:|---:|
| 100 ms | −0,008530 | 1,15606 | 0,88290 |
| 200 ms | −0,008530 | 1,13975 | 0,88711 |
| 600 ms | −0,010496 | 1,17196 | 0,83865 |

Bei erhöhter Verdunstung in der mittleren oder letzten Sekunde gab es keine Überschneidung. Die Rechnungen ändern weder Durst noch Gesundheit.

## Zwei Abstände und eine Geschwindigkeit

[Rosenköpfchen passten ihren Anflug an eine schwingende Stange an](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Blaugenick-Sperlingspapageien passten die Fußbewegungen beim Kontakt an die Oberfläche an](https://pubmed.ncbi.nlm.nih.gov/31385573/). Wir untersuchten ausschließlich die Geometrie vor dem Kontakt.

[Zwei gerundete Abstände](tests/ReturnedRailChecks.cs) ergeben eine Geschwindigkeitsschätzung. Für den früheren Abstand U, den aktuellen Abstand X, das Zeitintervall h und eine konstante relative Verzögerung d in diesem Intervall ergibt sich (U − X)/h − dh/2. Bei gleichem U führt ein größeres X zu einer geringeren Geschwindigkeit. Die größte Geschwindigkeit und der größte Abstand wären als Messpaar unvereinbar.

[Mit `-PairedGap` lassen sich 14.400 Fälle ausgeben](tests/Measure-SupportEdge.ps1). Nach der Messung durfte sich die Beschleunigung um bis zu ±400 px/s² ändern. Die gemeinsame Messgröße senkte in 1.610 Fällen die obere Geschwindigkeitsgrenze. Die Einstufung für die ersten 10 ms blieb gleich. 6.590 Durchgänge waren sicher, 3.430 lagen jenseits der Frist, 400 ließen anfänglichen Kontakt zu und 3.980 blieben offen.

Bei einem Raster von 2 px ergaben 40 ms Messabstand 140 sichere Durchgänge unter 1.800 Fällen, gegenüber 150 bei 25 ms. Ein längeres Intervall kann die Geschwindigkeitsspanne verkleinern, während die Rundung ihre Mitte verschiebt. Die Landegrenzen blieben unverändert.

## Wenn zwei Druckfolgen aufeinanderrücken

[Sensorische Fasern im Sprunggelenk von Hühnern passten sich unterschiedlich schnell an Reize an](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Blaugenicksperlingspapageien passten die Zehen beim Kontakt an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Zwei australische Papageienarten lieferten Vergleichsdaten zu Stoffwechsel und Wasserverlust](https://pubmed.ncbi.nlm.nih.gov/29440360/). Intervalle, Signalkosten und Nachfüllraten sind Modellannahmen. Die folgenden Ergebnisse stammen aus der Simulation ohne Kalibrierung für Graupapageien.

Die [Bilanz](src/HeatWaterBalance.cs) behält die Gesamtzahlen der gesendeten, eingetroffenen und weitergeleiteten Impulse auch nach Ablauf des Druckfensters. [2.880 Messungen mit `-CloseFoot` ausgeben](tests/Measure-ToeSequence.ps1). Wir wiederholten drei Druckverläufe in sechs Abständen. Das Senden kostet eine Einheit, die Ankunft zwei und die Weiterleitung eine halbe. Eine Einheit entspricht 1/4096 J/kg. Nach drei Sekunden waren alle gesendeten Impulse eingetroffen.

| Abstand der Startzeiten, ms | Gesendet | Weitergeleitet | Gesamtkosten, Einheiten | Höchster Reservebedarf am antwortenden Fuß, Einheiten |
|---:|---:|---:|---:|---:|
| 100 | 696 | 269 | 2.222,5 | 1.049,75 |
| 125 | 732 | 275 | 2.333,5 | 1.106,25 |
| 150 | 750 | 284 | 2.392 | 1.133,75 |
| 200 | 795 | 302 | 2.536 | 1.197,5 |
| 300 | 813 | 308 | 2.593 | 1.156,25 |
| 600 | 813 | 308 | 2.593 | 882,94 |

Hier trug der antwortende Fuß die frühere Dauerlast. Bei 200 ms blieb weniger Zeit zur Erholung. Der Spitzenbedarf stieg trotz geringerer Gesamtkosten gegenüber 300 ms. Nach drei Sekunden betrugen Stoffwechselenergie, gespeicherte Wärme und Nettowassergewinn bei 200 ms Abstand 6,82552 J/kg, 3,07552 J/kg und 0,10319 mg/kg. Bei 300 ms waren es 6,84408 J/kg, 3,09408 J/kg und 0,10551 mg/kg.

## Wenn auch die Geschwindigkeit gerundet wird

[Rosenköpfchen passten ihre Geschwindigkeit beim Anflug auf bewegte Äste an](https://pubmed.ncbi.nlm.nih.gov/40260591/). In der [getrennten Berechnung](tests/ReturnedRailChecks.cs) können Abstand und Annäherungsgeschwindigkeit unabhängig um bis zu einen halben Rasterschritt abweichen. Für die früheste Ankunft kombinieren wir den schnellsten zulässigen Start mit dem kürzesten Abstand. Für die späteste verwenden wir den langsamsten Start und den längsten Abstand. Die Annäherungsgeschwindigkeit muss während der gesamten 10 ms positiv bleiben.

[21.600 Kombinationen mit `-RoundedPair` ausgeben](tests/Measure-SupportEdge.ps1). Jede Zelle zählt die sicheren Durchgänge unter denselben 1.800 Fällen. Die zusätzliche Beschleunigung kann innerhalb von ±400 px/s² variieren.

| Abstandsraster, px | Exakte Geschwindigkeit | Raster 4 px/s | Raster 16 px/s | Raster 64 px/s |
|---:|---:|---:|---:|---:|
| 0,25 | 1.200 | 1.200 | 1.200 | 1.070 |
| 0,5 | 1.180 | 1.180 | 1.170 | 1.030 |
| 1 | 830 | 820 | 800 | 700 |
| 2 | 400 | 400 | 400 | 220 |

Über alle drei Geschwindigkeitsraster wurden 640 zuvor sichere Durchgänge und 770 zuvor sicher ausgeschlossene Durchgänge ungewiss. Ein möglicher Anfangskontakt bleibt getrennt. Diese Zahlen messen keine sichtbaren Sprünge in der laufenden Animation. Die Kollisionsgrenzen blieben unverändert.

## Zwei Lastfolgen und derselbe Erholungszeitpunkt

[Sensorische Fasern im Sprunggelenk von Hühnern passen sich unterschiedlich an Druck an](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Blaugenicksperlingspapageien passten die Zehen bei Kontakt an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Zwei australische Papageienarten lieferten Vergleichsdaten zu Stoffwechsel und Wasserverlust](https://pubmed.ncbi.nlm.nih.gov/29440360/). Die Kosten der Signale und die Nachfüllraten sind Modellannahmen ohne Kalibrierung für Graupapageien.

Die [Bilanz](src/HeatWaterBalance.cs) integriert das Energiedefizit jedes Fußes über die Zeit. Für jede Millisekunde zählt der Mittelwert aus Anfangs- und Endstand. So lässt sich erfassen, wie viel Energie wie lange fehlte. Das erzeugt keinen weiteren Verbrauch. Eine Einheit entspricht 1/4096 J/kg.

[2.400 Beobachtungen mit `-RepeatFoot` ausgeben](tests/Measure-ToeSequence.ps1). Wir wiederholten drei Druckverläufe. Die anfängliche Dauerlast auf einer separaten Zehe trat nur in der ersten Folge auf. Die Tabelle zeigt den antwortenden Fuß, der diese Last trug und die Hälfte der ungenutzten Nachfüllrate des anderen Fußes nutzen konnte.

| Abstand der Startzeiten, ms | Höchster Reservebedarf, Einheiten | Defizitintegral, Einheiten mal Sekunden | Beide Speicher wieder voll, ms seit Beginn |
|---:|---:|---:|---:|
| 600 | 882,94 | 872,82 | 2.041 |
| 800 | 674,25 | 696,07 | 2.041 |
| 1.000 | 674,25 | 580,99 | 2.109 |

Nach 3 s ergaben alle Durchläufe dieselbe Stoffwechselenergie (6,84408 J/kg), gespeicherte Wärme (3,09408 J/kg) und Nettowasserzunahme (0,10551 mg/kg). Eine einzelne Schlussmessung hätte die Unterschiede verdeckt.

## Der Abstand zwischen zwei Pixeln

[Rosenköpfchen passten den Anflug an eine bewegte Sitzstange an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Bei [7.200 künstlichen Messungen mit `-RoundedGap`](tests/Measure-SupportEdge.ps1) rundeten wir den zuletzt gemessenen Abstand und ließen in beiden Richtungen einen halben Rasterschritt Fehler zu. Die anfängliche Annäherungsgeschwindigkeit ist bekannt. Die zusätzliche Beschleunigung kann 10 ms lang innerhalb von ±400 px/s² variieren.

| Raster, px | Sicherer Durchgang | Nach 10 ms | Anfangskontakt möglich | Ankunft ungewiss |
|---:|---:|---:|---:|---:|
| 0,25 | 1.200 | 600 | 0 | 0 |
| 0,5 | 1.180 | 600 | 0 | 20 |
| 1 | 830 | 600 | 0 | 370 |
| 2 | 400 | 400 | 200 | 800 |

Die [Geometrieprüfung](tests/ReturnedRailChecks.cs) liefert Zeit- und Geschwindigkeitsgrenzen nur bei sicherem Durchgang aus positivem Abstand. Bei 910 der 3.610 sicheren Durchgänge nahm das Tempo auf der schnellsten Bahn zu. Dann lag die höchste Geschwindigkeit am fernen Rand des Intervalls, der früheste Durchgang dagegen am nahen Rand. Die Berechnung bleibt von Flug und Kollisionen der laufenden Version getrennt.

## Nach dem letzten Druckimpuls

[Rezeptoren im Sprunggelenk von Hühnern passten sich unterschiedlich schnell an Reize an](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Blaugenicksperlingspapageien passten die Zehen bei Kontakt an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Bei zwei australischen Papageienarten wurden Stoffwechsel und Wasserverlust durch Verdunstung gemessen](https://pubmed.ncbi.nlm.nih.gov/29440360/). Die Vergleiche regen getrennte Messungen an. Lasten, Umwandlungskosten und Zeiten sind Modellannahmen ohne Kalibrierung für Graupapageien.

Die [Bilanz](src/HeatWaterBalance.cs) erfasst den letzten Energieverbrauch durch Signale und die erste nachfolgende Millisekunde, in der beide lokalen Speicher wieder voll sind. Neuer Verbrauch löscht den letzten Erholungszeitpunkt. [1.200 Beobachtungen mit `-ReleasedFoot` ausgeben](tests/Measure-ToeSequence.ps1). Die Dauerlast auf einer separaten Zehe endet bei 400 ms. Der letzte Druckverlauf erreicht bei 480 ms null. Signale kosten noch bis 599 ms Energie.

Jeder Durchlauf verbraucht 1.532,5 Einheiten zu je 1/4096 J/kg. Jeder Fuß darf hier die Hälfte der ungenutzten Nachfüllrate des anderen Fußes übernehmen. Die Abfrage im Abstand von 1 oder 250 ms ergibt denselben Erholungszeitpunkt.

| Frühere Dauerlast | Beide Speicher voll bei ms | Stoffwechselenergie J/kg | Gespeicherte Wärme J/kg | Nettowassergewinn mg/kg |
|---|---:|---:|---:|---:|
| Ausgangsfuß | 1.187 | 2,99886 | 1,43636 | 0,06236 |
| Antwortender Fuß | 1.256 | 2,99697 | 1,43589 | 0,06212 |

Die letzten drei Spalten zeigen die Werte bei 1.250 ms. Im zweiten Fall fehlten zu diesem Zeitpunkt noch 5,8125 Einheiten. Ein leeres Zeitfeld bedeutet, dass seit der letzten Entnahme noch keine vollständige Auffüllung beider Speicher beobachtet wurde.

## Früher und doch langsamer

[Rosenköpfchen passten ihre Geschwindigkeit beim Anflug auf bewegte Äste an](https://pubmed.ncbi.nlm.nih.gov/40260591/). In der [getrennten Geometrie](tests/ReturnedRailChecks.cs) beginnt die zusätzliche Beschleunigung bei +400 oder −400 px/s² und wechselt 3 ms nach der letzten Messung das Vorzeichen. Das Beobachtungsfenster dauert 10 ms. Bei positiver Annäherungsgeschwindigkeit entspricht das Integral der doppelten Beschleunigung über denselben Weg der Änderung des Geschwindigkeitsquadrats. Die beiden konstanten Extremwerte begrenzen daher die Geschwindigkeit am Ziel auch bei variabler Beschleunigung.

[3.600 Bahnen mit `-SwitchedEntry` ausgeben](tests/Measure-SupportEdge.ps1). Von 2.400 Durchgängen erfolgten 1.200 früher und langsamer oder später und schneller als bei der jeweiligen Vergleichsbahn ohne Zusatzbeschleunigung. In einem Beispiel sank die Durchgangszeit von 7,864 auf 7,851 ms und die Geschwindigkeit von 219,636 auf 218,909 px/s. Aus Strecke und Zeit bei angenommener konstanter Beschleunigung ergaben sich absolute Geschwindigkeitsfehler von 0,429–1,489 px/s. Die übrigen 1.200 Bahnen erreichten die Linie im Beobachtungsfenster nicht. Flugbahn und Kollisionsgrenzen der laufenden Version blieben unverändert.

## Zwei Angaben zum selben Ast

Der [Leser](src/NeighbourHabitat.cs) vergleicht `perch` mit dem optionalen Feld `perchExactPx` derselben Meldung. Beide verwenden dieselbe Reihenfolge der Endpunkte, denselben Ursprung und physische Desktop-Pixel. Das Zusatzfeld enthält die ungerundeten Koordinaten `x0, y0, x1, y1` und einen positiven ganzzahligen Zeitstempel `sampledUtcMs`, der höchstens dem Veröffentlichungszeitpunkt entspricht. Auch beim erneuten Abruf verfällt eine Messung nach mehr als 3.000 ms.

Die [Anzeige](src/CareReading.cs) kann die größte absolute Koordinatendifferenz und das Messalter zeigen. Eine [künstliche Meldung](tests/PeerStampChecks.cs) mit negativen horizontalen Koordinaten und Skalierung 1,5 ergab 0,75 Pixel Differenz. Eine zweite Skalierung entfällt. Auch bei fehlenden, ungültigen oder veralteten Zusatzdaten gelten die bisherigen Endpunkte. Aus der Differenz allein lässt sich weder Bewegung noch die Ursache sichtbarer Sprünge ableiten.

## Geschwindigkeit beim Überqueren

[Rosenköpfchen passten ihre Anfluggeschwindigkeit beim Landen auf einem schwingenden Ast an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Bei [5.400 künstlichen Bahnen mit `-EntrySpeed`](tests/Measure-SupportEdge.ps1) hatten jeweils drei Bahnen denselben zuletzt gemessenen Abstand und dieselbe Annäherungsgeschwindigkeit. Nur die anschließende Beschleunigung änderte sich um −400, 0 oder +400 px/s². Nach 10 ms beträgt der Geschwindigkeitsunterschied zur mittleren Bahn genau ±4 px/s. Der Abstand verändert sich um 0,02 Pixel in Gegenrichtung.

[Zwei Rechnungen](tests/ReturnedRailChecks.cs) bestimmen den ersten Durchgang durch die Bezugslinie innerhalb von 10 ms. Für Abstand G, Annäherungsgeschwindigkeit V und konstante relative Verzögerung D prüfen wir 2G / (V + √(V² − 2DG)) durch Intervallhalbierung. In 1.200 Dreiergruppen überquerten alle drei Bahnen die Linie. In den übrigen 600 bleiben Zeitpunkt und Geschwindigkeit leer. Am jeweiligen Durchgang lagen die langsameren Bahnen im Mittel 2,285 px/s unter der mittleren Bahn und die schnelleren 2,264 px/s darüber. Die getrennte Rechnung bewegt keinen Vogel und ändert keine Kollisionsgrenze.

## Ein Zeitfenster in zwei Paketen

Ein 40-ms-Audiofenster kann mitten in einem Paket enden. Zogen wir die wartenden Abtastwerte und den ungenutzten Paketrest getrennt ab, verschob sich das Ende mitunter um einen darstellbaren Zeitschritt. Die [Hörverarbeitung](src/Hearing.cs) zieht jetzt beides zusammen ab und nutzt den ursprünglichen Zählerstand, wenn die Abtastung genau zum Raster der Uhr passt.

[2.304 künstliche Abfragen mit `-WindowClock` exportieren](tests/Measure-SightForecast.ps1). Bei acht Paketaufteilungen fragten wir einen Gleitkommaschritt vor dem Ende, genau am Ende und einen Schritt danach ab. An der Grenze kamen 290 fehlende Messungen zurück. Unmittelbar davor entfielen 120 verfrühte Messungen. Jeweils die Hälfte betraf Stille. Eine fehlende Messung bleibt von einem stillen Zeitfenster unterscheidbar. Wir prüften ausschließlich die Zeitmessung ohne Mikrofon und Sprechererkennung.

## Zwischen den drei Zeitpunkten

[Rosenköpfchen passten ihre Geschwindigkeit beim Anflug auf eine bewegte Stange an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Die [bisherige Geometrie](#drei-mögliche-messzeitpunkte) erlaubte drei Zeitpunkte für die ältere von zwei Geschwindigkeitsmessungen. Jetzt ist jedes Alter von 4 bis 6 ms möglich, begrenzt durch die verstrichene Zeit.

Die nominelle Geschwindigkeit ändert sich linear. Wir interpolieren die Schranken an beiden Enden. In jedem Teilintervall erweitern wir den Bereich der Geschwindigkeitsänderung in der Mitte um 400 px/s² mal die halbe Dauer. Wir behalten die größte Strecke, die mit einem Teilintervall und der letzten Messung vereinbar ist. Daraus folgt eine vorsichtige Untergrenze der Reststrecke.

[75.600 Geometrien mit `-ContinuousSpeed` exportieren](tests/Measure-SupportEdge.ps1). Bei einem tatsächlichen Alter von 4,5 ms und einer Auflösung von 1 px/s stieg die Zahl engerer Grenzen gegenüber der letzten Messung allein von 1.440 mit einem Intervall auf 4.980 mit acht und 5.160 mit sechzehn. Alle drei Varianten ließen 25.220 Aktualisierungen zu. Bei genau bekanntem Zeitpunkt waren es 25.222. An fünf geprüften Zeitpunkten und bei zwei Auflösungen kam keine verspätete Aktualisierung durch. Die Rechnung bleibt von der Flugsteuerung getrennt.

## Das erste Kamerabild und der erste Abtastwert

Ein Kamerabild und der Beginn eines Lauts können denselben Zeitstempel haben. Rechnet man die Empfangszeit vor Abzug der Wartezeit in Sekunden um, liegt dieses erste Bild mitunter knapp außerhalb des Lauts. Eine großzügigere Grenze lässt auch ein um den kleinsten darstellbaren Schritt verspätetes Bild durch. Diesen Ansatz haben wir verworfen.

Die [Geräteuhr](src/Hearing.cs) behält jetzt den ursprünglichen Zählerstand. Entspricht ein Abtastschritt einer ganzen Zahl von Zählschritten und passt die Position aus dem Decoder genau auf dieses Raster, ziehen wir die Verzögerung vor der Umrechnung in Sekunden ab. Für Zwischenwerte und Uhren ohne diese Information bleibt die bisherige Rechnung erhalten. [Die Prüfung der Gesichtserkennung](src/People.cs) vergleicht die Zeitpunkte weiterhin strikt.

[1.728 künstliche Fälle mit `-PartnerOnset` exportieren](tests/Measure-SightForecast.ps1). Bei 10 MHz Takt und 16 kHz Audio erfassten wir an 48 Wortanfängen wieder das zeitgleiche Bild. In 16 Fällen deckte die Sicht den ganzen Abschnitt ab und die Verknüpfung zum Laut kam wieder zustande. In den übrigen 32 begann das Wort später im Abschnitt. Alle um eine Mikrosekunde verspäteten Bilder blieben ausgeschlossen. Jeder Laut zählte einmal. Die Zeitprüfung benötigte weder Kamera noch Aufnahme und identifiziert keinen Sprecher.

## Drei mögliche Messzeitpunkte

[Rosenköpfchen passten beim Landen an einer bewegten Stange ihre Geschwindigkeit an](https://pubmed.ncbi.nlm.nih.gov/40260591/). In der [Geometrie mit zwei Messungen](#zwei-geschwindigkeiten-im-selben-anflug) ist der ältere Wert diesmal genau 4, 5 oder 6 ms alt, höchstens so alt wie die verstrichene Verzögerung. Für jeden Zeitpunkt begrenzen wir die Strecke mit beiden Geschwindigkeiten und derselben Zusatzbeschleunigung von höchstens ±400 px/s². Wir verwenden die größte mögliche Strecke. Passt kein Zeitpunkt, zählt nur die letzte Messung.

[75.600 Geometrien mit `-DiscreteSpeed` exportieren](tests/Measure-SupportEdge.ps1). Jede Zelle zählt rechtzeitige Freigaben für ein tatsächliches Alter von **4 / 5 / 6 ms** in dieser Reihenfolge.

| Auflösung | Nur letzter Wert | Drei mögliche Zeitpunkte | Zeitpunkt bekannt |
|---|---:|---:|---:|
| 1 px/s | 25.220 / 25.220 / 25.220 | 25.222 / 25.220 / 25.220 | 25.222 / 25.222 / 25.220 |
| 4 px/s | 25.184 / 25.184 / 25.184 | 25.188 / 25.186 / 25.184 | 25.188 / 25.190 / 25.184 |

Die Annahme von 5 ms bei einer tatsächlich 4 ms alten Messung ließ je Auflösung zwei verspätete Aktualisierungen durch. Mit drei möglichen Zeitpunkten war es im untersuchten Raster keine. Zwischenzeiten sind damit nicht abgedeckt. Das Ergebnis erklärt keinen sichtbaren Sprung. Die Flugsteuerung blieb unverändert.

## Ein Laut in zwei Warteschlangen

[Kapitel 2](https://ereader.perlego.com/1/book/1812692/8) und [8 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/14) gaben den Anstoß, wiederholte Präsentationen von Belegen für einen Zusammenhang zu trennen. [Alex wählte Gegenstände anhand mehrerer Merkmale aus](https://pubmed.ncbi.nlm.nih.gov/1395498/). Hier fragen wir zuerst, ob eine zweite Meldung überhaupt eine neue Beobachtung liefert.

Zieht man unterschiedliche Wartezeiten von zwei Empfangszeiten ab, kann das Ende desselben nichtsprachlichen Lauts geringfügig abweichen. Das [Hörgedächtnis](src/LanguageMemory.cs) berücksichtigt nun Rundungsfehler beim Zeitvergleich. Die [Prüfung der Verknüpfung](src/Cognition.cs) nutzt dieselbe Genauigkeit für den bestehenden Mindestabstand von 30 s. Sekundenbruchteile bleiben erhalten.

[1.152 künstliche Fälle mit `-SoundReplay` exportieren](tests/Measure-SightForecast.ps1). Wir variierten Warteschlangenlänge, Zeitursprung und Abtastphase. Bei null Zeitabstand entfielen 21 doppelte Wahrnehmungen samt Ortszählungen. Bei genau 30 s kamen 46 gültige Verknüpfungen hinzu. Die übrigen 1.085 Ergebnisse blieben gleich, auch die Kontrollen einen Abtastschritt davor und danach bei 16 kHz. Wir nutzten keine Tonaufnahme. Die Prüfung betrifft nur die Zeitmessung und sagt nichts über Sprechererkennung oder Wortverständnis aus.

## Zwei Geschwindigkeiten im selben Anflug

[Rosenköpfchen passten ihre Anfluggeschwindigkeit an einer schwingenden Stange an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Die separate Geometrieberechnung nutzt zwei gerundete Werte der Annäherungsgeschwindigkeit, bei Empfang und bis zu 5 ms zuvor. Wir berücksichtigen den Positionsverlauf und begrenzen die zusätzliche Beschleunigung auf ±400 px/s². Zwischen den Messungen integrieren wir die höchste mit beiden Werten vereinbare Geschwindigkeit.

[75.600 künstliche Anflüge mit `-PairedSpeed` exportieren](tests/Measure-SupportEdge.ps1). Eine höhere Untergrenze der Reststrecke ändert selten, ob eine Aktualisierung noch rechtzeitig wäre.

| Geschwindigkeitsauflösung | Engere Untergrenze | Mit besserem Einzelwert zugelassen | Mit beiden zugelassen |
|---|---:|---:|---:|
| 1 px/s | 12.540 | 25.220 | 25.222 |
| 2 px/s | 7.320 | 25.210 | 25.210 |
| 4 px/s | 5.680 | 25.190 | 25.190 |
| 8 px/s | 1.320 | 25.188 | 25.188 |

Die beiden zusätzlichen Fälle sind Spiegelbilder. Bei 7,36 ms Verzögerung stieg die Grenze von −0,000966 auf +0,000634 px. Im untersuchten Raster ging keine Freigabe verloren und keine verspätete Aktualisierung kam durch. Der kleine Unterschied erklärt keinen sichtbaren Sprung. Die Flugsteuerung blieb unverändert.

## Wenn die Sicht nach Wortbeginn abläuft

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) und die [Kapitel 5](https://ereader.perlego.com/1/book/1812692/11) und [6 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) führen zu einer praktischen Frage für das Modell. Wann waren beide Objekte für einen Vergleich sichtbar?

Ein Paar wurde 2,5 Sekunden vor einem Wort bestätigt. Die aktuelle Sicht galt drei Sekunden lang. Verschwand das zweite Objekt 500 ms nach Wortbeginn, behielt das [Wortgedächtnis](src/LanguageMemory.cs) das Paar. Schon 0,125 ms später konnte eine passende Meldung aus der Zeit vor dem Wort den Vergleich löschen. Jetzt prüft das Modell auf beiden Zeitachsen, ob der bestehende Vergleich bei Wortbeginn gültig war. Es braucht weiterhin ein gültiges Bild, das das Verschwinden des zweiten Objekts belegt. Die aktuelle Sicht wird nicht verlängert.

[1.152 Fälle mit `-CompanionAge` exportieren](tests/Measure-SightForecast.ps1). Bei 500,125 und 625 ms blieben insgesamt 16 zuvor verlorene Vergleiche erhalten. Die übrigen 1.136 Ergebnisse blieben unverändert. Keiner der 552 verzögerten Kontrollfälle erhielt eine Zuordnung. Der Test prüft die zeitliche Gültigkeit der Beobachtung. Er belegt kein Wortverständnis.

## Wenn der Messzeitpunkt in einem Intervall liegt

[Rosenköpfchen passten beim Landen auf einer schwingenden Stange ihre Anfluggeschwindigkeit an](https://pubmed.ncbi.nlm.nih.gov/40260591/). In der [vorigen Rechnung](#wie-alt-ist-die-geschwindigkeitsmessung) war das Alter des Geschwindigkeitswerts bekannt. Jetzt beträgt es 5 ± 1 ms, begrenzt durch die verfügbare Zeit. Aus gerundeten Positionen und der Grenze von 400 Pixel/s² für zusätzliche Beschleunigung bestimmen wir eine Bewegungsgrenze für alle möglichen Messzeitpunkte. Nur das künstliche Messgerät kennt das tatsächliche Alter.

[75.600 Geometrien mit `-UncertainSpeed` exportieren](tests/Measure-SupportEdge.ps1). Gezählt werden Meldungen, die die bisherigen Bedingungen erfüllen und eine positive Untergrenze für den verbleibenden Abstand haben.

| Geschwindigkeitsauflösung | 4 ms | 5 ms | 6 ms |
|---|---:|---:|---:|
| 1 Pixel/s | 25.210 | 25.180 | 25.170 |
| 4 Pixel/s | 25.174 | 25.172 | 25.170 |

Bei einem tatsächlichen Alter von 4 ms ließ die Annahme von genau 5 ms in beiden Auflösungen je zwei verspätete Meldungen zu. Die Intervallrechnung ließ auf diesem Raster keine zu. Bei 6 ms kamen zu den 25.170 auch ohne Geschwindigkeitswert verwendbaren Meldungen keine weiteren hinzu. Das Ergebnis gilt für die separate Geometrieprüfung. Die Flugsteuerung blieb unverändert.

## Eine Meldung zwischen zwei Sichtverlusten

[Alex’ Vergleiche zweier Objekte](https://pubmed.ncbi.nlm.nih.gov/16812572/) und die [Kapitel 5](https://ereader.perlego.com/1/book/1812692/11) und [6 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) führen zu einer engeren Frage. Kann das Modell das Objektpaar behalten, das bei Wortbeginn zu sehen war?

Das erste Objekt verschwand 250 ms nach Wortbeginn, das zweite nach 375 ms. Dazwischen traf eine Messung aus der Zeit vor dem Wort ein. Sie ersetzte den Eintrag des verbliebenen Objekts durch einen inhaltlich identischen Eintrag. Das [Gedächtnis](src/LanguageMemory.cs) verwies noch auf den alten. Eine weitere passende Meldung nach 875 ms löschte deshalb den Vergleich. Jetzt folgt das Gedächtnis nur dem direkten Nachfolger der letzten Messung, sofern beide Oberflächen übereinstimmen. Die ursprüngliche Beobachtungszeit bleibt erhalten.

[1.152 Fälle mit `-BetweenLoss` exportieren](tests/Measure-SightForecast.ps1). 24 Vergleiche blieben erhalten, 1.128 Ergebnisse unverändert. Keiner der 552 verzögerten Kontrollfälle erhielt eine Zuordnung. Beide Objekte blieben außer Sicht. Der Versuch prüft die Kontinuität der Beobachtung. Wortverständnis wurde dabei nicht untersucht.

## Wie alt ist die Geschwindigkeitsmessung?

[Rosenköpfchen passten beim Landen auf einer schwingenden Stange ihre Anfluggeschwindigkeit an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Die [frühere Rechnung](#geschwindigkeit-aus-gerundeten-positionen) ging von einer Messung beim Eintreffen der Meldung aus. Jetzt schätzen wir die Bewegung bis zum tatsächlichen Messzeitpunkt und lassen für den Rest des Intervalls bis zu 400 Pixel/s² zusätzliche Beschleunigung zu. Das Alter der Messung ist auf die Länge des Intervalls begrenzt.

[Beide Verzögerungen mit `-AgedSpeed` exportieren](tests/Measure-SupportEdge.ps1). Jede Zeile enthält die Zahl der verwendbaren Meldungen bei 75.600 künstlichen Anflügen. Mit Zeitstempel wurde keine Meldung nach dem Überqueren der Grenze akzeptiert.

| Höchstalter | 1 Pixel/s | 2 Pixel/s | 4 Pixel/s | 8 Pixel/s |
|---|---:|---:|---:|---:|
| 0 ms | 25.220 | 25.210 | 25.184 | 25.188 |
| 2 ms | 25.216 | 25.212 | 25.190 | 25.186 |
| 5 ms | 25.202 | 25.180 | 25.186 | 25.170 |

Wer die 5 ms alte Messung wie eine aktuelle behandelt, akzeptiert bei den beiden feinsten Auflösungen jeweils zwei verspätete Meldungen. In einem Fall betrug der geschätzte Abstand +0,001558 Pixel, der tatsächliche −0,000248 Pixel. Diese Abweichung liegt weit unter einem Pixel. Sie erklärt keinen sichtbaren Sprung im laufenden Programm. Die Flugsteuerung blieb unverändert.

## Wenn beide Objekte aus dem Blick geraten

Die [Kapitel 5](https://ereader.perlego.com/1/book/1812692/11) und [6 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) behandeln Objektvergleiche. [Pepperberg untersuchte, wie Alex Gemeinsamkeiten und Unterschiede erkannte](https://pubmed.ncbi.nlm.nih.gov/16812572/). Wir prüfen eine engere Frage. Waren zu Wortbeginn beide Objekte sichtbar?

Das [Wortgedächtnis](src/LanguageMemory.cs) kann einen bestätigten Vergleich erhalten, wenn 250 ms nach Wortbeginn beide Objekte gleichzeitig aus dem Blick geraten oder das zweite erst 125 ms später verschwindet. Ein oder zwei verspätete Meldungen müssen für beide Oberflächen mit der ursprünglichen Messung übereinstimmen. Keines der verdeckten Objekte gilt wieder als sichtbar. Ein fehlendes zweites Bild bestätigt kein Verschwinden.

[1.152 Fälle mit `-BothHidden` exportieren](tests/Measure-SightForecast.ps1). 32 zuvor verlorene Vergleiche blieben erhalten. Die übrigen 1.120 Ergebnisse blieben unverändert. In allen 544 verzögerten Kontrollfällen unterblieb die Zuordnung. Der Versuch prüft die zeitliche Verarbeitung im Gedächtnis. Er belegt kein Wortverständnis.

## Geschwindigkeit aus gerundeten Positionen

[Rosenköpfchen passten beim Landen auf einer schwingenden Stange ihre Anfluggeschwindigkeit an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Die vorige Berechnung setzte eine eigene Messung der Geschwindigkeitsänderung voraus. Diesmal liefert das künstliche Messgerät nur die Gesamtgeschwindigkeit des Vogels beim Eintreffen der Meldung. Aus jeder Dreiergruppe gerundeter Positionen der vorigen 100 ms grenzen wir die erwartete Geschwindigkeit bei konstanter Beschleunigung ein. Wir ziehen diesen Bereich vom Messintervall ab. Die zusätzliche Beschleunigung bleibt auf 400 Pixel/s² begrenzt.

[75.600 Fälle mit `-TotalSpeed` exportieren](tests/Measure-SupportEdge.ps1). Ohne Geschwindigkeitsmessung waren 25.170 Meldungen verwendbar. Bei Rundung auf 1, 2, 4 und 8 Pixel/s kamen 50, 40, 14 und 18 hinzu. Keine kam auf diesem Raster zu spät. Bei 1 Pixel/s entfielen 38 Gewinne auf zusätzliches Bremsen, 12 auf unveränderten Verlauf und keiner auf zusätzliche Beschleunigung. Die Rundungsgrenzen verschieben sich, daher sinkt die Zahl nicht bei jedem Schritt. Die Rechnung blieb auf die separate Geometrie beschränkt. Der laufende Flug blieb unverändert.

## Zwei Meldungen vor und nach dem Blickwechsel

[Alex’ Vergleichsaufgaben](https://pubmed.ncbi.nlm.nih.gov/16812572/) und [Kapitel 5 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/11) regen dazu an, das ursprüngliche Paar für einen Vergleich zu bewahren. In der [vorigen Prüfung](#ein-früher-gesehenes-paar-behalten) verspätete sich nur eine Meldung. Bei zwei Meldungen änderte die erste trotz gleicher Merkmale die letzte Aufnahmezeit. Dadurch konnte die zweite einen gültigen Vergleich löschen.

Die Bilder entstanden 1,25 und 0,25 Sekunden vor dem Wort. Sie trafen 0,125 und 0,875 Sekunden nach Wortbeginn ein. Ein Gegenstand verschwand nach 0,25 Sekunden. Das [Wortgedächtnis](src/LanguageMemory.cs) hält jetzt fest, bis wann die Messungen beider Flächen übereinstimmten. Der Zeitpunkt des ursprünglichen Vergleichs bleibt gleich. Eine veränderte Fläche unterbricht die Folge.

[192 Fälle mit `-PairedReports` ausgeben](tests/Measure-SightForecast.ps1). Acht verlorene Vergleiche blieben erhalten. Die übrigen 184 Fälle blieben gleich. Keine der 88 verzögerten Kontrollen erhielt einen Vergleich. Der verdeckte Gegenstand blieb außer Sicht. Wir prüfen lediglich die zeitliche Zuordnung und den Erhalt der Belege.

## Was eine Geschwindigkeitsmessung zurückgewinnt

Die [bisherige Anflugrechnung](#bewegung-während-der-übertragung) erlaubte während der Übertragung einer Astposition eine zusätzliche Beschleunigung von bis zu 400 px/s². Nun fragen wir, was ein getrennter, gerundeter Messwert für die zusätzliche Geschwindigkeit bei Empfang aussagt. Auch bei einer Geschwindigkeitsdifferenz von null am Ende kann ein Punkt in 10 ms durch Beschleunigen und Bremsen 0,01 px zusätzlich zurücklegen.

[75.600 künstliche Fälle mit `-SpeedBin` ausgeben](tests/Measure-SupportEdge.ps1). Zu den 25.170 angenommenen Meldungen kamen bei Intervallbreiten von 1, 2, 4 und 8 px/s jeweils 50, 40, 38 und null rechtzeitige Aktualisierungen hinzu. Auf diesem Raster wurde keine verspätete Meldung angenommen. Die ursprüngliche Vorauswahl blieb erhalten. Diese Rechnung setzt eine getrennte Messung der zusätzlichen Geschwindigkeit voraus. Weder laufende Sensoren noch Flugsteuerung nutzen diese Annahme.

## Ein früher gesehenes Paar behalten

In [Kapitel 5](https://ereader.perlego.com/1/book/1812692/11) und [Kapitel 6 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) geht es um Beziehungen zwischen zwei Gegenständen. [Pepperberg untersuchte bei Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) Paare, die alle, einige oder keine der untersuchten Eigenschaften gemeinsam hatten. Unsere Frage ist enger gefasst. Kann ein verspätetes Bild einen vorher bestätigten Vergleich löschen?

Zwei Bilder bestätigten 3,75 und 2,50 Sekunden vor dem Wort eine grüne und eine rote Fläche. Ein weiteres Bild entstand 1,25 Sekunden vor Wortbeginn. Die rote Fläche verschwand 0,25 Sekunden nach Wortbeginn. Als das dritte Bild 0,875 Sekunden nach Wortbeginn eintraf, verlor das [Wortgedächtnis](src/LanguageMemory.cs) den Vergleich.

Wenn durch eine Blickwendung genau ein Gegenstand verschwindet, bleiben die Messwerte beider Flächen jetzt kurz erhalten. Bei beiden müssen Klasse, Position, Umriss und Merkmale übereinstimmen. Die Reihenfolge der Erkennung spielt keine Rolle. Nur der ursprüngliche Vergleich kann einmal zählen. Es wird kein Bild gespeichert. Die verdeckte Fläche wird dadurch nicht wieder sichtbar.

[192 Fälle mit `-PairClosure` ausgeben](tests/Measure-SightForecast.ps1). Von den 16 unveränderten Paaren erhielten zuvor acht und jetzt alle genau einen Vergleich. Bei den 88 verzögerten Kontrollen kam kein Vergleich hinzu. Dazu gehörten Farbwechsel auf beiden Seiten einzeln, Verschiebung, ein dritter Gegenstand, Beschnitt und Sichtverlust vor Wortbeginn. Die übrigen 184 Zeilen blieben gleich. Wir prüfen, ob frühere Belege erhalten bleiben. Sprachverständnis lässt sich daraus nicht ableiten.

## Bewegung während der Übertragung

[Messungen an landenden Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) behandeln neben der bewegten Stange auch die Anfluggeschwindigkeit. Wir ergänzten die [Berechnung zum Vorzeichenwechsel](#ein-vorzeichenwechsel-zwischen-zwei-messungen) um eine zusätzliche Beschleunigung des anfliegenden Punkts von −400, 0 oder +400 px/s² zwischen der ersten Folgeaufnahme und ihrer Zustellung. Die Aufnahme kann diese spätere Bewegung noch nicht zeigen.

Bei 7,3 ms Verzögerung erhöhte sich im positiven Fall die Annäherungsgeschwindigkeit um 2,92 px/s und die Strecke um 0,010658 px. In einem Fall bei 80 Hz ergab die frühere Rechnung noch 0,010410 px Abstand. Der Punkt lag bereits 0,000248 px jenseits der Grenze.

[75.600 Fälle mit `-ApproachChange` ausgeben](tests/Measure-SupportEdge.ps1). Bei *d* Sekunden Verzögerung ziehen wir unabhängig vom Vorzeichen 200 × *d*² Pixel ab. Von 25.284 zuvor angenommenen Meldungen blieben 25.170 erhalten. Acht verspätete und 106 rechtzeitige entfielen. In diesen Fällen wurde keine verspätete Meldung mehr angenommen. Die Beschleunigungsgrenze ist eine Modellannahme der separaten Geometrieprüfung. Die Flugsteuerung blieb unverändert.

## Wie alt war das Bild bei Wortbeginn?

Bei der [Prüfung mit einem Gegenstand](#das-aussehen-bei-wortbeginn) gingen in zwei Situationen noch Belege verloren. Ein bei Wortbeginn aktuelles Bild konnte vor dem Abwenden zu alt werden. Oder zwei verspätete Bilder stimmten genau überein, doch das erste änderte den letzten Aufnahmezeitpunkt und das zweite erschien dadurch zusammenhanglos.

Das [Wortgedächtnis](src/LanguageMemory.cs) prüft bei einer bereits bestätigten Zuordnung das Alter des Bildes bei Wortbeginn. Ein eigener Zeitstempel hält fest, bis wann die Messungen übereinstimmten. Der ursprüngliche Beobachtungszeitpunkt und das Zeitfenster für den Laut bleiben gleich. Ein verspätetes Bild kann den Gegenstand nicht wieder sichtbar machen.

| Übereinstimmende Bilder mit später Zustellung | Zuvor erhalten | Jetzt erhalten |
|---|---:|---:|
| Ein Bild, Sicht endet innerhalb von 500 ms | 8/8 | 8/8 |
| Ein Bild, Sicht endet nach mehr als 500 ms | 0/12 | 12/12 |
| Zwei Bilder, erstes noch vor Sichtverlust eingetroffen | 0/20 | 20/20 |

[736 Fälle mit `-OpeningAge` ausgeben](tests/Measure-SightForecast.ps1). In diesen 32 Zeilen änderten sich nur die beiden visuellen Gewichte. In 308 verzögerten Kontrollfällen ohne verbleibende Sicht blieben beide Gewichte bei null. In weiteren 20 blieb eine verschobene Fläche sichtbar. Der Laut zählte jedes Mal nur einmal. Die Trennung von Merkmalen und Objektidentität geht auf [Kapitel 4 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/10) und [Alex’ Merkmalsaufgabe](https://pubmed.ncbi.nlm.nih.gov/1395498/) zurück. Wir prüfen hier nur die zeitliche Zuordnung.

## Ein Vorzeichenwechsel zwischen zwei Messungen

Die [bisherige Rechnung](#wenn-sich-die-beschleunigung-zwischen-zwei-messungen-ändert) setzte voraus, dass die zusätzliche Beschleunigung nach ihrem Einsetzen konstant blieb. Jetzt darf sie zwischen −400 und +400 px/s² das Vorzeichen wechseln. Diese Grenzen sind Modellannahmen. [Landungen von Rosenköpfchen auf einer schwingenden Stange](https://pubmed.ncbi.nlm.nih.gov/40260591/) liefern einen Vergleich.

Selbst bei Rückkehr zur vorhergesagten Position kann die Geschwindigkeit abweichen. Bei gleicher Endgeschwindigkeit ist die Verschiebung am größten, wenn die Stange früh beschleunigt und spät bremst. Dieser Extremfall begrenzt den Geschwindigkeitsverlust, der noch zur Messung passt. Bis zum Eintreffen der Meldung lassen wir die stärkste Bremsung zu.

Bei den ersten 13 Verzögerungen überschätzte die alte Rechnung den Abstand 2.848 Mal, akzeptierte aber keine verspätete Meldung. Nahe einem Grenzübertritt ergänzten wir eine Verzögerung von **7,36 ms**. Bei 80 Hz und einem Vorzeichenwechsel 3,125 ms nach der Vorhersage ergab die alte Rechnung noch 0,00417 px Abstand. Der Punkt lag bereits 0,00121 px jenseits der Grenze.

[25.200 Fälle mit `-Reversal` ausgeben](tests/Measure-SupportEdge.ps1). Über alle 14 Verzögerungen sank die Zahl der Überschätzungen von 3.128 auf null. Die neue Rechnung behielt 8.428 von 8.456 zuvor angenommenen Meldungen bei. Vier verspätete und 24 rechtzeitige entfielen. Das betrifft nur die Geometrieprüfung. Die Flugsteuerung blieb unverändert.

## Das Aussehen bei Wortbeginn

[Kapitel 4 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/10) behandelt Farbe und Form getrennt. Bei [einem Versuch mit Alex](https://pubmed.ncbi.nlm.nih.gov/1395498/) kennzeichneten zwei Merkmale einen von sieben Gegenständen. Gefragt war ein drittes. Wir prüfen eine Voraussetzung. Bleibt ein Wort mit dem Aussehen eines eindeutig zugeordneten Gegenstands verbunden, wenn dieser aus dem Blick gerät?

Zwei Bilder bestätigten den Gegenstand 3,75 und 2,50 Sekunden vor dem Wort. Das dritte, identische Bild entstand 1,25 Sekunden davor. Die Sicht endete 0,25 Sekunden nach Wortbeginn. Traf das dritte Bild erst 0,875 Sekunden nach Wortbeginn ein, behielt der [bisherige Code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/3d1da257eed66f8add7ff05276ad4caa304868c2/jako-juli/jako/src/LanguageMemory.cs#L563-L570) das Gewicht für die Klasse von 0,846. Die Gewichte für Merkmale und Begriff fielen jeweils von eins auf null.

Das [Wortgedächtnis](src/LanguageMemory.cs) hält während der Zustellfrist kurz die Messwerte der bestätigten Oberfläche fest. Position, Ausdehnung, Umriss und Merkmale des verspäteten Bildes müssen übereinstimmen. Dann bleiben beide Gewichte bei eins. Der Gegenstand bleibt außer Sicht, das Wort zählt einmal und es werden keine Bildpunkte gespeichert.

[80 Fälle mit `-PriorFeature` ausgeben](tests/Measure-SightForecast.ps1). Bei unveränderter Oberfläche stimmen jetzt alle acht Ergebnisse unabhängig von der Reihenfolge der Verarbeitung überein. In den 36 verzögerten Kontrollfällen erhielten die Merkmale kein Gewicht, etwa bei Farbwechsel, Verschiebung, mehrdeutiger Sicht oder Verschwinden vor dem Wort. Daraus lässt sich kein Sprachverständnis ableiten.

## Wenn sich die Beschleunigung zwischen zwei Messungen ändert

[Versuche mit Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) untersuchten die Landung auf einer schwingenden Stange. In einer getrennten Geometrieprüfung fragen wir, was sich aus zwei Positionsmessungen ableiten lässt. Die frühere Rechnung setzte die Änderung der Beschleunigung zum Zeitpunkt der Vorhersage an. Bei späterem Beginn kann dieselbe Verschiebung eine größere Geschwindigkeitsänderung verbergen.

Bei 80 Hz änderte sich die Beschleunigung 3,125 ms nach der Vorhersage. Die nächste Meldung traf einschließlich 7,3 ms Verzögerung nach 19,8 ms ein. Die alte Rechnung ergab noch 0,00151 px Abstand. Der Punkt war bereits 0,01000 px über die Grenze hinaus.

Die neue Untergrenze erlaubt eine einmalige konstante Änderung um bis zu ±400 px/s² zu einem beliebigen Zeitpunkt bis zur nächsten Aufnahme. Dieselbe gerundete Position begrenzt den Geschwindigkeitsverlust bis zur Zustellung. [Ausgabe mit `-DelayedChange`](tests/Measure-SupportEdge.ps1). Wir verglichen 540 Anflüge, 13 Verzögerungen und fünf mögliche Zeitpunkte pro Intervall.

| In 35.100 Fällen | Frühere Annahme | Unbekannter Beginn |
|---|---:|---:|
| Abstand überschätzt | 2.270 | 0 |
| Meldungen angenommen | 5.456 | 5.448 |
| Bei Annahme schon über der Grenze | 8 | 0 |

18 Meldungen entfielen, zehn rechtzeitige kamen hinzu. Der Grenzwert ist eine Modellannahme. Die Flugsteuerung verwendet diese Rechnung nicht.

## Zwei Bilder vor der Unterbrechung

[Kapitel 10 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) und [eine Studie zu versteckten Gegenständen bei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/9090138/) regen dazu an, Erinnerung und aktuelle Sichtbarkeit zu trennen. Unsere Prüfung geht einer engeren Frage nach. Kann die späte Verarbeitung des zweiten Bildes eine Begegnung aus der Wertung nehmen, obwohl beide Bilder bei freier Sicht entstanden?

Die [vorige Version](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/5d95f5a7e2b58d61c350a545bc1be297d52a2efb/jako-juli/jako/src/LanguageMemory.cs#L874-L883) hielt den Gegenstand zu Recht aus dem aktuellen Blickfeld heraus. Dabei ging auch eine gültige frühere Bestätigung verloren. Die [neue Version](src/LanguageMemory.cs) merkt sich für jede unterbrochene Klasse die Zeitpunkte und den Bestätigungsstand. Sie prüft die unmittelbar vorherige Aufnahme. Ein leeres Bild dazwischen trennt das Paar. Ein drittes Bild ohne Unterbrechung erhöht das Gewicht nicht. Dieser Eintrag enthält weder Bilder noch Merkmalsvektoren.

| Zweite Aufnahme relativ zum Wortbeginn | Sofort angekommen | Verspätet, früher | Verspätet, jetzt |
|---|---:|---:|---:|
| −1,50 s, Sicht endete vor dem Wort | 0,900 | 0 | 0,900 |
| −1,50 s, Sicht endete nach Wortbeginn | 0,919 | 0 | 0,919 |
| +0,50 s | 0,967 | 0 | 0,967 |
| +2,50 s | 0,833 | 0 | 0,833 |
| +5,75 s, nach Ablauf der sechs Sekunden eingetroffen | 0,617 | 0 | 0,617 |

Die ersten Aufnahmen der beiden oberen Zeilen entstanden bei −2,75 und −1,875 s. Nur im zweiten dieser Beispiele war der Gegenstand zu Wortbeginn noch sichtbar. Die Zahlen geben das Gewicht der Wortverknüpfung an. Nach der Unterbrechung blieb der Gegenstand in allen fünf Beispielen außer Sicht.

[160 Fälle mit `-PriorSight` ausgeben](tests/Measure-SightForecast.ps1). Die Ergebnisse stimmen jetzt in allen 80 Paaren überein. In 30 der 32 korrigierten Fälle wurde das fehlende Gewicht wiederhergestellt. In den übrigen beiden Fällen galt eine einzelne Sichtung als unsicher. Ein Wortverständnis lässt sich daraus nicht ableiten.

## Ein Messwert in zwei Rechnungen

[Rosenköpfchen stimmen ihren Anflug auf eine bewegte Sitzstange ab](https://pubmed.ncbi.nlm.nih.gov/40260591/). Beim [geraden Anflug](#wenn-beide-prognosen-zu-spät-liegen) geht die Anfangsposition des Astes auch in die Berechnung seiner Beschleunigungsänderung ein. Bei unabhängiger Behandlung beider Fehler konnten zwei unvereinbare Extremfälle zusammentreffen.

Jetzt verwenden wir in beiden Termen dieselbe Anfangsposition. Für die Positionsgrenze des anfliegenden Punktes nutzen wir außerdem alle Dreiergruppen früherer Messungen. Bei 7.020 Fällen ergaben sich 3.378.960 Dreiergruppen. Für jede davon haben wir die quadratische Interpolation unabhängig nachgerechnet.

Bei 80 Hz, 7,3 ms Verzögerung und einem Raster von 1/16 Pixel stieg eine Untergrenze beispielsweise von −0,057 auf +0,033 Pixel. Bei der Übermittlung betrug der Referenzabstand +0,124 Pixel. Eine positive Untergrenze zeigt, dass unter den Modellannahmen noch ein Abstand besteht. Seine genaue Größe bleibt ungewiss.

| Zusätzliche Verzögerung | Bisher nutzbar | Jetzt nutzbar |
|---|---:|---:|
| 3,7 ms | 176 | 178 |
| 7 ms | 130 | 142 |
| 7,3 ms | 98 | 104 |
| Alle 13 Verzögerungen | 1.840 | 1.860 |

Alle 20 verspäteten Messungen blieben ausgeschlossen. Zehn rechtzeitige Messungen waren weiterhin unsicher. Die Wurzel des mittleren quadratischen Fehlers der Annäherungsgeschwindigkeit sank leicht von 5,280 auf 5,266 Pixel/s. [Mit `-JointMargin` ausgeben](tests/Measure-SupportEdge.ps1). Geschwindigkeit und Beschleunigung des Astes sind vor der Schätzung bekannt. Danach bleibt die Änderung der Beschleunigung konstant. Nur die erste gerundete Folgemessung liefert Hinweise auf diese Änderung. Die Rechnung steuert keinen Flug.

## Der erste Blick nach einer Unterbrechung

[Kapitel 10 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) und [Untersuchungen zu verdeckten Gegenständen bei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/9090138/) gaben den Anstoß, Erinnerung und erneute Sichtung zu trennen. Dieser Vergleich prüft lediglich den Umgang der Software mit Zeitstempeln.

Ein Wort beginnt bei 0 s. Die Kamera bestätigt einen Gegenstand bei −3,5 s und nimmt ihn bei −1,5 s erneut auf. Bei −0,75 s verschwindet er aus dem Blickfeld. Bei +1 s ist er wieder auf einem einzigen neuen Bild zu sehen. Ein zweiter Gegenstand bleibt während der Unterbrechung sichtbar.

| Ankunft des Bildes von −1,5 s | [Bisheriger Code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/97abc1525fabc0735e03d439643f084bba0b07e6/jako-juli/jako/src/LanguageMemory.cs#L868-L880) | [Aktueller Code](src/LanguageMemory.cs) |
|---|---:|---:|
| Sofort | 0,767 | 0,767 |
| Nach der Unterbrechung bei +0,25 s | 0,933 | 0,767 |
| Gleiche Verzögerung und weiteres neues Bild bei +2,5 s | 0,933 | 0,833 |

Die Werte geben das Gewicht der Verknüpfung zwischen Wort und Umgebung an. Der verbleibende Wert von 0,767 stammt aus der früheren Begegnung. Das verspätete Bild kann weiterhin belegen, dass die Klasse auf der alten Aufnahme vorkam. Es bestätigt keine Rückkehr mehr. Bei unvollständiger Sicht zu Wortbeginn setzt der separate Kameravergleich aus.

[64 Fälle mit `-AcrossTurn` ausgeben](tests/Measure-SightForecast.ps1). Nur 12 Ergebnisse änderten sich. In diesen Fällen war der verschwundene Gegenstand auf dem alten Bild zu sehen und das Bild traf erst nach der Unterbrechung ein. Das Nachbarobjekt war in allen 64 Fällen bei +1 s weiterhin sichtbar. Wir haben auch [eine ältere Prüfung](tests/MemberLossChecks.cs) korrigiert, die bei langsamer Verarbeitung eine zusätzliche sichtbare Klasse erwartete.

## Wenn beide Prognosen zu spät liegen

[Rosenköpfchen passen den Anflug an eine schwingende Sitzstange an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Kann in unserem geradlinigen Rechenbeispiel eine neue Position vor beiden geschätzten Übertrittszeiten eintreffen und trotzdem zu spät kommen?

Bei einem Anflug kam die Messung nach 20,50 ms an. Die Prognosen lagen bei 21,04 und 20,95 ms. Laut unabhängiger Referenz war der Übertritt bereits nach 19,73 ms erfolgt.

Für jeden der [540 Anflüge](#die-erste-position-nach-der-vorhersage) untersuchten wir 13 Verzögerungen zwischen 0 und 10 ms. Aus drei gerundeten Positionen bei −100, −50 und 0 ms sowie der kleinsten mit der Messung vereinbaren Beschleunigungsänderung ermittelten wir eine Untergrenze für den verbleibenden Abstand. Liegt sie bei null oder darunter, bleibt die erste Prognose bestehen. Die Referenzbahn dient nur der Auswertung.

Jeder Abstand ergibt sich aus der Differenz zweier gerundeter Koordinaten. Der Fehler kann daher einen ganzen Rasterschritt betragen. Zur unabhängigen Kontrolle setzten wir für jede der drei Positionen beide Fehlergrenzen ein. Bei insgesamt 56.160 Berechnungen entsprach der kleinste der jeweils acht Werte in jedem Fall der Untergrenze.

| Zusätzliche Verzögerung | Laut beiden Prognosen rechtzeitige Änderungen | Bereits zu spät | Bei positiver Untergrenze verwendet |
|---|---:|---:|---:|
| 0 ms | 204 | 0 | 204 |
| 3,7 ms | 186 | 8 | 176 |
| 7,3 ms | 116 | 10 | 98 |
| 8 ms | 64 | 2 | 62 |
| Alle 13 Verzögerungen | 1.890 | 20 | 1.840 |

Die Grenze schloss alle 20 verspäteten und zusätzlich 30 rechtzeitige Änderungen aus. Gegenüber der unveränderten ersten Prognose sank die Wurzel des mittleren quadratischen Fehlers der Annäherungsgeschwindigkeit über 7.020 Fälle von 6,527 auf 5,280 Pixel/s. Vorausgesetzt sind eine stetige Annäherung, eine konstante Beschleunigung im jeweiligen Abschnitt und begrenzte Rundungsfehler. [Mit `-DeliveryMargin` ausgeben](tests/Measure-SupportEdge.ps1). Die Rechnung steuert keinen Flug.

## Was war zu Wortbeginn sichtbar?

[Kapitel 14 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) und [eine Studie mit Graupapageien zu interaktivem Lernen und Video](https://pubmed.ncbi.nlm.nih.gov/24897459/) regen zu einer Frage nach den Lernbedingungen an. Welche Hinweise begleiten ein Wort? Wir untersuchten einen zeitlichen Aspekt im Programm.

Ein Gegenstand war erstmals 7,5 Sekunden vor dem Wort zu sehen. Das letzte Bild entstand 1,25 Sekunden vor dem Wort, traf aber erst 62,5 ms nach Wortbeginn ein. Der Bildzähler erfasste den Gegenstand korrekt. Bei der allgemeineren Wortverknüpfung ging sein Beitrag vollständig verloren.

| Letztes Bild | [Bisheriger Stand](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/29e0fd9467a065f4674952904fb9710004c04aab/jako-juli/jako/src/LanguageMemory.cs#L981-L988) bei Verzögerung | [Neuer Stand](src/LanguageMemory.cs) bei beiden Zeitfolgen |
|---|---:|---:|
| Längere Begegnung, Gegenstand noch sichtbar | 0 | 0,721 |
| Längere Begegnung, leeres Bild | 0,721 | 0 |
| Kürzliche Begegnung, Gegenstand bestätigt | 0,842 | 0,850 |
| Kürzliche Begegnung, leeres Bild | 0,850 | 0,842 |

In der letzten Zeile bleibt die Spur einer Bestätigung von vor 2,375 Sekunden erhalten. Das leere Bild entfernt nur das zusätzliche Gewicht der aktuellen Sichtbarkeit. Ein gültiges Bild, das spätestens zu Wortbeginn aufgenommen wurde, kann den visuellen Teil der offenen Beobachtung korrigieren. Weitere Ansichten desselben durchgehend sichtbaren Gegenstands erhöhen dieses Anfangsgewicht nicht.

[64 Fälle mit `-OpeningContext` ausgeben](tests/Measure-SightForecast.ps1). Die 48 verzögerten Fälle stimmen jetzt mit den 16 unmittelbaren Vergleichen überein. Aus diesen Verknüpfungsgewichten lässt sich kein Wortverständnis ableiten.

## Die erste Position nach der Vorhersage

[Rosenköpfchen passen den Landezeitpunkt an bewegte Sitzstangen an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Wann kommt eine neue Position rechtzeitig, um eine Schätzung zu verbessern? Nur bei 540 von 1.620 simulierten Anflügen traf vor dem vorhergesagten Grenzübertritt eine weitere Messung ein. Dieselben 540 Messungen lagen auch vor dem unabhängig berechneten Übertritt.

![Bei zunehmend gröberem Raster ließ sich die Richtung in 72, 72, 46, 12 und 2 von jeweils 72 Fällen ermitteln.](first-report.svg)

Für diesen geraden Anflug ist die ursprüngliche Bewegung des Astes bis auf die Anfangsposition bekannt. Aus gerundeten Messwerten über 100 ms berechneten wir die möglichen Anfangspositionen. Dann verwendeten wir die kleinste mit der neuen Messung vereinbare Beschleunigungsänderung. Blieb auch null möglich, behielten wir die bisherige Schätzung bei.

Lange Striche kennzeichnen die 204 Änderungen mit eindeutiger Richtung, kurze die übrigen 156. In den 180 unveränderten Fällen außerhalb der Grafik blieb die ursprüngliche Vorhersage erhalten. Über alle 540 Fälle sank die Wurzel des mittleren quadratischen Fehlers für die Zeit von 0,317 auf 0,277 ms und für die Annäherungsgeschwindigkeit von 6,527 auf 4,890 Pixel/s.

[Mit `-FirstReport` ausgeben](tests/Measure-SupportEdge.ps1). Die Rechnung setzt eine konstante Differenz der Beschleunigung nach der Vorhersage und eine Übermittlung ohne zusätzliche Verzögerung voraus. Sie steuert keinen Flug.

## Wenn die Bildfolge wechselt

[Die Forschung zur Objektpermanenz bei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/9090138/) und [Kapitel 10 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) regen dazu an, Erinnerungen von aktuellen Sichtungen zu unterscheiden. Wir prüften eine einfachere Frage. Kann eine neue Kamerafolge nachträglich einen Gegenstand mit einem früheren Wort verknüpfen?

Das Wort begann bei 0 s. Bei 6,25 s begann eine neue Kamerafolge. Anschließend bestätigten zwei verspätete Bilder aus der neuen Folge einen Gegenstand. Ihre Aufnahmezeiten waren 4,5 und 5,75 s. Ein separater Bildzähler verbuchte für das frühere Wort korrekt keinen Treffer. Die allgemeinere Wortverknüpfung hing jedoch vom Zeitpunkt der Spracherkennung ab.

| Wort erkannt | Früheres Gewicht | Neues Gewicht |
|---|---:|---:|
| Zu Beginn | 0 | 0 |
| Nach dem Wechsel, vor Eintreffen der Bilder | 0,617 | 0 |
| Nach Eintreffen der Bilder | 0,617 | 0 |

Wir korrigierten zwei Stellen im [Wortgedächtnis](src/LanguageMemory.cs). Noch nicht verarbeitete Wörter erhalten Bestätigungen nur aus ihrer ursprünglichen Bildfolge. Wird ein Wort erst nach dem Wechsel erkannt, kann die neue Folge es auch nicht nachträglich korrigieren.

[96 Fälle mit `-SeriesBoundary` ausgeben](tests/Measure-SightForecast.ps1). Mit dem [bisherigen Quellcode](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/e0a231faba899fd3e51054fecfa5683f5f3068f5/jako-juli/jako/src/LanguageMemory.cs#L905-L911) erhielten acht Fälle zusätzliche Hinweise. Nur diese acht Ergebnisse änderten sich. Bei durchgehender Bildfolge behielt dieselbe verspätete Bestätigung ihr Gewicht von 0,617. Eine frühere Bestätigung bei 3,125 s behielt auch nach dem Wechsel das Gewicht 0,792. Die Hinweise auf Wasser und den benachbarten Vogel blieben erhalten. Diese Modellgewichte geben keine Auskunft über das Wortverständnis. Gespeicherte Erinnerungen blieben unberührt.

## Eine Vorhersage und drei mögliche Verläufe

[Eine Studie untersuchte die Landung von Rosenköpfchen auf einer schwingenden Sitzstange](https://pubmed.ncbi.nlm.nih.gov/40260591/). In der [separaten Geometrieprüfung](tests/ReturnedRailChecks.cs) hielten wir die Bewegung während der ersten 100 ms gleich. Erst nach der Vorhersage änderten wir die Beschleunigung des Astes. Bei 2,94 Pixeln Restabstand und 300 Pixel/s Annäherung ergab die Schätzung ohne Rundung immer 10 ms und 288 Pixel/s.

| Zusätzliche Beschleunigung in Anflugrichtung (Pixel/s²) | Referenzzeit (ms) | Relative Geschwindigkeit an der Grenze (Pixel/s) |
|---:|---:|---:|
| −400 | 9,932 | 292,055 |
| 0 | 10,000 | 288,000 |
| +400 | 10,070 | 283,887 |

Wir rechneten zusätzlich mit vorab bekannter Änderung. Beim Viertelpixelraster sank die Wurzel des mittleren quadratischen Geschwindigkeitsfehlers über 216 veränderte Bahnen von 10,024 auf 8,454 Pixel/s. In 82 Fällen stieg der Fehler. Die Rundung kann die ursprüngliche Schätzung in beide Richtungen verschieben.

[Alle 1.620 Fälle mit `-AfterReport` ausgeben](tests/Measure-SupportEdge.ps1). Die Referenzrechnung verfolgt Vogel und Ast getrennt. Die Messgrenze liegt 40 Pixel vom Ast entfernt. Die Daten betreffen die Relativbewegung vor dem Kontakt und steuern keine Landung.

## Welcher Laut darf das Bild nutzen?

In [Pepperbergs Untersuchung mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) konnte der Graupapagei angeben, dass zwei Gegenstände keines der gefragten Merkmale gemeinsam hatten. [Kapitel 6 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) regt zu einer Unterscheidung im Programm an. Eine Aussage über Abwesenheit erfordert ausreichende Sicht. Eine unterbrochene Beobachtung liefert dafür keinen Beleg.

Ein unklares Bild bei 104,75 s unterbrach eine Beobachtung, die bis 106 s dauern sollte. Den zweiten Laut erkannte das Modell bei 107 s. Das nächste klare Bild traf vor oder nach dieser Erkennung ein. Zwei spätere Bilder zeigten denselben Gegenstand. Die Tabelle zählt die Bestätigungen in diesem Beispiel.

| Aufnahmezeit des klaren Bildes | [Bisheriger Stand](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/69c1c49a848278fb92c03e7e5a53c70d8878b5ad/jako-juli/jako/src/SightForecast.cs#L531-L539), vorher / nachher | [Neuer Stand](src/SightForecast.cs), vorher / nachher |
|---|---:|---:|
| 105,875 s | 1 / 0 | 0 / 0 |
| 106 s | 1 / 0 | 0 / 0 |
| 106,125 s | 1 / 1 | 1 / 1 |

Die ersten beiden Zeilen bleiben **ohne Wertung**. Sie zählen weder als Treffer noch als Fehler. Die zeitliche Grenze der abgebrochenen Beobachtung bleibt erhalten. Für einen später beginnenden Laut muss auch das erste Bild nach dieser Grenze liegen. Die abgebrochene Beobachtung selbst bleibt unbewertet.

[60 Paare mit `-FailedOpening` ausgeben](tests/Measure-SightForecast.ps1). Die Reihenfolge der Verarbeitung änderte das Ergebnis in keinem Paar mehr. Von 36 Paaren mit gültigem Anfang bestätigten sechs den Gegenstand. Diese Zahlen beschreiben den Aufbau der Beispiele. Sie messen kein Sprachverständnis.

## Wie viel vom Anflug zählt?

[Rosenköpfchen stimmen ihre Landung auf die Bewegung der Sitzstange ab](https://pubmed.ncbi.nlm.nih.gov/40260591/). In einer separaten Rechnung untersuchten wir, wie genau frühere Positionen den Eintritt in einen Radius von 40 Pixeln um einen bewegten Ast vorhersagen.

Rundet man die Positionen von Vogel und Ast, kann sich die berechnete Verzögerung ändern. Für einen geraden Anflug berechneten wir den größten Einfluss dieser Rundung auf die Schätzung aus 75 ms. Umfasste der mögliche Bereich die Null, bezogen wir verfügbare ältere Messungen desselben Abschnitts ein. Den letzten Abstand korrigierten wir höchstens um einen Rasterschritt. Spätere Positionen blieben der Auswertung vorbehalten.

Beim Viertelpixelraster nutzten 126 von 288 Schätzungen ältere Messungen. Der Zeitfehler sank in 66 Fällen, stieg in 58 und blieb in zwei gleich. Über alle 288 Fälle sank die Wurzel des mittleren quadratischen Fehlers für die Zeit von 0,449 auf 0,426 ms und für die Geschwindigkeit von 5,748 auf 5,673 Pixel/s. Bei vier weiteren Auflösungen blieb die ursprüngliche Schätzung erhalten. [1.440 Vergleiche mit `-GridEntry` ausgeben](tests/Measure-SupportEdge.ps1). Das Ergebnis gilt für einen einzelnen geraden Abschnitt. Die Flugsteuerung erhält keine dieser Vorhersagen.

## Zwei Laute und ein verspätetes Bild

[Alex konnte eine Größenbeziehung auf neue Situationen übertragen](https://pubmed.ncbi.nlm.nih.gov/1935007/). [Kapitel 1 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) regt dazu an, den Beitrag der ersten Begegnung gesondert zu betrachten. Hier stellt sich zunächst eine einfachere Frage. Kann dem Programm die Begegnung entgehen, weil zwei Sensoren ihre Daten in anderer Reihenfolge liefern?

![Das gleiche Bild erreicht das Modell einmal vor und einmal nach der Verarbeitung des zweiten Lauts.](capture-order.svg)

Der Kreis markiert die Aufnahme bei 107 s, das Quadrat die Ankunft des Bildes im Modell. Die Raute steht für die Erkennung des zweiten Lauts bei 107,50 s. In A trifft das Bild sofort ein, in B erst bei 107,75 s. Zwei spätere Bilder bei 109 und 111 s zeigen einen Gegenstand.

Die erste Beobachtung endet bei 106 s. In B wartete die [frühere Version](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/ac40409ecfeae438da127bc54aa1c0e2bce0063c/jako-juli/jako/src/SightForecast.cs#L474-L484) noch auf die letzten Bilder und verwarf den zweiten Laut. Aus zwei Beobachtungen mit einer Bestätigung wurde eine einzige ohne Bestätigung.

Das [aktualisierte Modell](src/SightForecast.cs) kann die Kennung und die Zeitangaben eines weiteren unabhängigen Lauts vormerken. Der Erkennungszeitpunkt bleibt erhalten. Ein verspätetes Bild kann die nächste Beobachtung nur eröffnen, wenn es **nach dem vorigen Zeitfenster und spätestens bei der Erkennung des neuen Lauts** aufgenommen wurde. Ein Neustart der Kamerareihe verwirft den vorgemerkten Laut. Für den Übergang werden weder Bilder noch Tonaufnahmen gespeichert.

[54 Paare mit `-Successor` ausgeben](tests/Measure-SightForecast.ps1). Beide Lieferfolgen stimmen bei der Zahl abgeschlossener Beobachtungen, auswertbarer Ziele und Bestätigungen sowie bei der zeitlichen Einordnung überein. Ob ein Laut ein bestimmtes Objekt vorhersagt, bleibt offen.

## Wenn sich die Geschwindigkeit beim Anflug ändert

In der [simulierten Anfluggeometrie](tests/ReturnedRailChecks.cs) schätzten wir Geschwindigkeit und Verzögerung aus denselben 75 ms vor der Vorhersage. Wir halten die Verzögerung bis zum ersten Eintritt in den Radius von 40 Pixeln konstant. Wenn die geschätzte Bahn an der Grenze zum Stillstand kommt oder vorher umkehrt, geben wir keinen Eintrittszeitpunkt an.

Bei einer Reststrecke von 2,343 Pixeln lag die geschätzte Geschwindigkeit bei 284,06 Pixel/s. Bei gleichbleibender Geschwindigkeit ergaben sich 8,25 ms. Mit Verzögerung ergaben sich 8,39 ms und 274,33 Pixel/s beim Eintritt. Die unabhängige Rechnung ergab 8,43 ms und 272,91 Pixel/s.

| Raster | Zeitfehler (ms), konstant → veränderlich | Geschwindigkeitsfehler (Pixel/s), konstant → veränderlich | Größerer Zeitfehler von 288 |
|---|---:|---:|---:|
| Ohne Rundung | 0,299 → 0,046 | 9,56 → 1,27 | 0 |
| 1/256 Pixel | 0,299 → 0,046 | 9,56 → 1,27 | 14 |
| 1/64 Pixel | 0,300 → 0,054 | 9,59 → 1,35 | 38 |
| 1/16 Pixel | 0,328 → 0,140 | 9,66 → 2,10 | 92 |
| 1/4 Pixel | 0,526 → 0,449 | 10,20 → 5,75 | 130 |

Die Tabelle zeigt die Wurzel des mittleren quadratischen Fehlers. [Daten mit `-ChangingEntry` ausgeben](tests/Measure-SupportEdge.ps1). Beim Viertelpixelraster reichten zehn Vorhersagen über das nächste Bild hinaus. Diese Schätzungen blieben unverändert. [Eine Studie an Rosenköpfchen auf einer schwingenden Sitzstange](https://pubmed.ncbi.nlm.nih.gov/40260591/) gab den Anstoß zur Untersuchung der Relativbewegung. Unsere Messgrenze liegt vor der Landung. Die Flugsteuerung erhält keine dieser Vorhersagen.

## Vor dem nächsten Bild

[Eine Studie an Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) untersuchte Landungen auf beweglichen Sitzstangen. In unserer [separaten Simulation](tests/ReturnedRailChecks.cs) betrachten wir ein einfacheres Ereignis. Wann sinkt der Abstand zwischen den beiden projizierten Positionen erstmals auf 40 Pixel? Diese Grenze liegt vor dem Kontakt.

In einem Beispiel maßen wir zunächst 49,80 und 25 ms später 42,34 Pixel Abstand. Daraus ergeben sich 298,32 Pixel/s Annäherungsgeschwindigkeit. Eine quadratische Anpassung an die letzten 75 ms liefert 284,06 Pixel/s. Bei jeweils gleichbleibender Geschwindigkeit wären es noch 7,86 oder 8,25 ms bis zur Grenze. Auf der kontinuierlichen Referenzbahn erfolgte der Übertritt nach 8,43 ms. Die Geschwindigkeit war dann auf 272,91 Pixel/s gesunken.

![Zeitfehler bei fünf Positionsrastern. B hat auf jedem Raster einen kleineren Gesamtfehler als A. C verwendet ein späteres Bild.](entry-forecast.svg)

**A** verwendet die letzten beiden Abstände. **B** schätzt die aktuelle Geschwindigkeit aus den relativen Positionen der letzten 75 ms. **C** interpoliert im Nachhinein, sobald eine Position innerhalb der Grenze vorliegt. Nur A und B liefern Vorhersagen. Beide geben bei ausreichenden Daten für jede Messung außerhalb der Grenze eine neue Schätzung ab. Wir werten die letzte aus. Null Pixel auf der Achse bedeutet ohne Rundung.

Bei 1.440 künstlichen Anflügen war die Wurzel des mittleren quadratischen Fehlers für B auf jedem Raster kleiner. Bei 114 einzelnen Anflügen war A dennoch genauer. Auf dem Viertelpixelraster lag die erste Meldung innerhalb der Grenze in 16 von 288 Fällen **vor** dem tatsächlichen Übertritt, um bis zu 0,615 ms. Die Rundung kann einen Messwert auf die andere Seite der Grenze versetzen.

[Daten mit `-BeforeEntry` ausgeben](tests/Measure-SupportEdge.ps1). Die letzten beiden Spalten trennen die Wirkung des gerundeten Restabstands vom gemeinsamen Einfluss der Geschwindigkeitsschätzung und späterer Geschwindigkeitsänderungen. Die 76 unsicheren Zeitintervalle bleiben gekennzeichnet. Keine der Vorhersagen steuert den Flug.

## Wenn eine vertraute Szene zurückkehrt

[Kapitel 10 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) und [Versuche mit versteckten Objekten bei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/9090138/) werfen die Frage auf, welche Erinnerung nach einer Unterbrechung bleibt. Wir vergleichen hier Vorhersagen für Objektklassen. Daraus lässt sich keine Wiedererkennung eines bestimmten versteckten Gegenstands ableiten.

In einer Szene kündigte ein Laut zwei Objektklassen an. In einer späteren Szene ließ er beide kaum erwarten. Wie viel Gewicht soll die frühere Erfahrung erhalten, wenn die erste Szene zurückkehrt? Nehmen wir für jede Klasse Vorhersagen von 75 % und 25 % an. Zwei Bilder bestätigen die erste Klasse. Die zweite ist nur einmal zu sehen.

Bisher erhöhte das [Modell](src/SightForecast.cs) allein aufgrund der bestätigten Klasse das Gewicht der früheren Szene von 0,50 auf 0,70. Fehlte die zweite Klasse tatsächlich, hätte der vollständige Vergleich das Gewicht bei 0,50 belassen. Im [Beobachtungsfenster](src/CareReading.cs) ist jetzt die mögliche Spanne zu sehen. Die einzelne Bestätigung zählt weiterhin. Die Gewichte mit und ohne Berücksichtigung des Lauts bleiben bis zu einem vollständigen Vergleich unverändert.

[108 Wiederbegegnungen mit `-PartialReturn` ausgeben](tests/Measure-SightForecast.ps1). Die Beispiele umfassen eine oder zwei dazwischenliegende Szenen, verspätete Anfangsbilder und drei verschiedene Lerngeschichten. In 60 Fällen blieb mindestens eine vorhergesagte Klasse unsicher. Ein flüchtiger Blick auf eine unbeteiligte Klasse blockierte das Lernen nicht.

## Wenn ein Objekt nur kurz auftaucht

[Alex konnte angeben, dass zwei Gegenstände kein gemeinsames Merkmal hatten](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Kapitel 6 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) führte uns bei Jako zu einer engeren Frage. Wie viel wissen wir, wenn ein Objekt nur in einem einzigen Bild erkannt wurde?

Ein vertrauter Laut und eine bekannte Szene treffen erstmals zusammen. Aus früheren Erfahrungen mit dem Laut in einer anderen Umgebung ergibt sich für zwei Objektklassen jeweils eine Wahrscheinlichkeit von 75 %. Allein aus der Szene ergeben sich 50 %. Zwei aufeinanderfolgende Bilder bestätigen die erste Klasse. Die zweite taucht nur einmal auf.

| Mögliches Ergebnis für die zweite Klasse | Mittlerer quadratischer Fehler mit Übertragung | Nur Szene |
|---|---:|---:|
| Bestätigt | 0,0625 | 0,25 |
| Abwesend | 0,3125 | 0,25 |

Bisher ließ das [Modell](src/SightForecast.cs) die unsichere Klasse weg. So stieg das Gewicht der Übertragung von 0,50 auf 0,60. Jetzt lernt die bestätigte Klasse weiter für sich. Beide Modelle der Zuverlässigkeit behalten ihre bisherigen Gewichte. Eine Wiederholung kann die erste Begegnung nicht ersetzen. [Die Anzeige](src/CareReading.cs) berücksichtigt unvollständige Beobachtungen in der Spanne für die mittlere Fehlerdifferenz. Sie reicht hier von −0,1875 bis +0,0625. Beide Vorhersagen könnten besser gewesen sein.

[108 Beispiele mit `-Glimpse` ausgeben](tests/Measure-SightForecast.ps1). In 60 blieb mindestens eine vorhergesagte Klasse unsicher. In 24 waren beide Vorzeichen möglich. Ein flüchtiger Blick auf eine unbeteiligte Klasse blockierte keine Aktualisierung. Die Zahlen gelten für diese künstlichen Beispiele. Wer nur aus vollständigen Vergleichen lernt, kann leichter erkennbare Szenen stärker gewichten.

## In welche Richtung bewegte sich der Ast?

Ein Ast kann zwischen zwei Bildern die Richtung wechseln. Bei einem [simulierten Anflug](tests/ReturnedRailChecks.cs) mit 40 Messungen pro Sekunde betrug der Abstand zum Ast zunächst 46,5 und 25 ms später 39,75 Pixel. Wann konnte er erstmals 40 Pixel erreicht haben?

Wir berücksichtigten ein Raster von 1/16 Pixel. Die Annäherungsgeschwindigkeit durfte sich nach der Vorhersage ändern und sollte durchgehend zwischen 130 und 460 Pixel/s liegen. Von beiden Enden aus gerechnet blieb ein gemeinsames Zeitfenster von 2,25 ms. Darin lag die horizontale Geschwindigkeit des Astes bei etwa −6,57 bis −1,32 Pixel/s. Über die vollen 25 ms blieb sogar das Vorzeichen offen. Die unabhängige Rechnung ergab −3,56 Pixel/s.

| Raster in Pixeln | Richtung im ganzen Intervall eindeutig | Richtung beim Eintritt eindeutig |
|---|---:|---:|
| Ohne Rundung | 202 | 266 |
| 1/256 | 202 | 264 |
| 1/64 | 198 | 230 |
| 1/16 | 150 | 166 |
| 1/4 | 4 | 4 |

[288 Messungen je Raster mit `-EntryBounds` ausgeben](tests/Measure-SupportEdge.ps1). Bei 76 von 1.440 Messungen fehlte ein sicheres Zeitintervall, bei weiteren 434 blieb die Richtung offen. Alle 930 bestimmten Vorzeichen stimmten mit der Referenz überein. Wir setzen eine einzige Annäherung, eine parabelförmige Astbewegung und den angegebenen Geschwindigkeitsbereich voraus. Den Bereich prüften wir mit 640 Messungen pro Sekunde. [Landungen von Unzertrennlichen](https://pubmed.ncbi.nlm.nih.gov/40260591/) gaben den Anstoß zur Untersuchung des Richtungswechsels. Die Pixelwerte stammen aus der Simulation. Die Rechnung steuert keinen Flug.

## Welche Rolle spielt das letzte Ergebnis?

[Kapitel 1 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) und [Alex’ Übertragung von Größenurteilen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regen dazu an, neue Kombinationen schon beim ersten Auftreten zu bewerten. In unserer [einfacheren Aufgabe](src/SightForecast.cs) nutzt eine Prognose nur die Szene. Die andere überträgt, was ein Laut andernorts vorhergesagt hat. Welche Quelle war bisher verlässlicher?

Ein Modell nimmt an, dass dieselbe Quelle verlässlicher bleibt. Ein zweites erlaubt einen einmaligen Wechsel. Beide sagen das Ergebnis vor der Aktualisierung voraus. In jedem Durchgang ergibt ein anderer Laut eine übertragene Prognose von 3/4. Die Szene allein ergibt 1/2. Die Tabelle zeigt das Gewicht der Übertragung **vor dem dritten Durchgang**.

| Erste zwei Ergebnisse | Stabil | Ein Wechsel möglich |
|---|---:|---:|
| Erschienen, ausgeblieben | 0,429 | 0,391 |
| Ausgeblieben, erschienen | 0,429 | 0,529 |
| Zweimal erschienen | 0,692 | 0,614 |

Für eine durchgehend stabile Beziehung setzten wir anfangs die Wahrscheinlichkeit 1/2 an. Ein Wechsel nach Beobachtung k erhält 1/(2k(k+1)). Vier laufende Werte erfassen beide Quellen vor und nach einem möglichen Wechsel. Alle Ziele einer Beobachtung tragen gemeinsam zu einer Aktualisierung bei.

Bei allen 64 Folgen aus sechs Ergebnissen schnitt das zweite Modell 37 Mal besser und 27 Mal schlechter ab. Der mittlere quadratische Fehler war insgesamt etwas höher, 0,26389 gegenüber 0,26354. [768 Messwerte mit `-Order` ausgeben](tests/Measure-SightForecast.ps1). Jede Folge umfasst sechs Schritte und wird mit einer und mit zwei Zielklassen geprüft. Beide Modelle dienen dem Vergleich und steuern keine Handlung.

## Wenn die Richtung unklar bleibt

[Untersuchungen an landenden Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) gaben den Anstoß, die Geschwindigkeit nahe einem Umkehrpunkt zu untersuchen. Der [separate Geometrietest](tests/ReturnedRailChecks.cs) prüft, ob die Astbewegung im ganzen Bildintervall beim Eintritt in den Radius von 40 px eine eindeutige Richtung hat.

Die Abstände müssen auch nach Berücksichtigung der Rundung beider Positionen auf beiden Achsen auf verschiedenen Seiten der Grenze liegen. Jede Dreiergruppe von Astpositionen aus den letzten 75 ms liefert für Anfang und Ende des Bildintervalls jeweils einen Bereich möglicher Geschwindigkeiten. Wir bilden die Schnittmengen. Bei einer Parabel ändert sich die Geschwindigkeit linear. Beide Enden müssen dasselbe eindeutige Vorzeichen ergeben.

| Raster | Richtung belegt | Eintritt unklar | Richtung im Intervall unklar |
|---|---:|---:|---:|
| Volle Präzision | 202 | 0 | 86 |
| 1/256 px | 202 | 0 | 86 |
| 1/64 px | 198 | 0 | 90 |
| 1/16 px | 150 | 12 | 126 |
| 1/4 px | 4 | 64 | 220 |

[1.440 Messungen für fünf Raster mit `-Direction` ausgeben](tests/Measure-SupportEdge.ps1). Alle ausgegebenen Vorzeichen stimmten auf diesen künstlichen Bahnen mit der unabhängigen Referenz überein. Leere Felder bedeuten Ungewissheit. Die Rechnung setzt synchrone Messungen in gleichen Zeitabständen und einen einzigen Grenzübertritt voraus. Sie beeinflusst die Flugsteuerung nicht.

## Wo ein Bruchteil verschwinden kann

Unter Windows rechnet [Julis Sender](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7b0fb187eaf83e8e0991b019527536c3818d0db3/jako-juli/juli/app/src/main/app.ts#L464-L468) die [beiden Astenden](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7b0fb187eaf83e8e0991b019527536c3818d0db3/jako-juli/juli/app/src/main/logic/habitat.ts#L244-L275) mit `dipToScreenPoint` um. In der [festgelegten Electron-Version](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7b0fb187eaf83e8e0991b019527536c3818d0db3/jako-juli/juli/app/package.json#L25) rundet der [Eingabekonverter](https://github.com/electron/electron/blob/v45.6.2/shell/common/gin_converters/gfx_converter.cc#L26-L44) beide Koordinaten auf ganze Zahlen, **bevor** die [Umrechnung für den Windows-Bildschirm](https://github.com/electron/electron/blob/v45.6.2/shell/browser/api/electron_api_screen.cc#L165-L189) erfolgt. [Jako liest Zahlenwerte](src/NeighbourHabitat.cs#L197-L204), kann aber einen verlorenen Bruchteil nicht rekonstruieren.

[Die Rechnung zur Eingaberundung](tests/Measure-PerchRounding.ps1) verwendet eine Auslenkung von einem geräteunabhängigen Pixel (DIP), beide Richtungen und 16 Startversätze. Von 512 Bewegungen verschwinden 384, die übrigen 128 ergeben Schritte von einer Einheit. So wird aus 600 → 600,4375 → 600,75 die Folge 600 → 600 → 601. Das Beispiel prüft nur die Eingaberundung. Die tatsächlichen Astpositionen und die Bildschirmskalierung bleiben offen.

## Wann hilft ein Laut in einer neuen Umgebung?

[Alex’ Übertragung relativer Größenurteile](https://pubmed.ncbi.nlm.nih.gov/1935007/) und [Kapitel 1 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) regen dazu an, neue Kombinationen vor jeder Übung zu bewerten. Unsere Frage ist enger gefasst. Lässt sich mit einem vertrauten Laut besser vorhersagen, ob ein Objekt erscheint, als allein anhand der Szene?

Das [Sitzungsgedächtnis](src/SightForecast.cs) gewichtet die [übertragene Vorhersage](#wenn-ein-laut-und-eine-szene-erstmals-zusammentreffen) und die Szene anfangs gleich. Nach jeder abgeschlossenen Beobachtung multipliziert es das Gewichtsverhältnis mit dem Verhältnis der Wahrscheinlichkeiten, die beide Vorhersagen dem eingetretenen Ergebnis gegeben haben. Bei mehreren Zielen zählt das geometrische Mittel dieser Verhältnisse. So trägt jede Beobachtung einmal zur Aktualisierung bei. Die [Anzeige](src/CareReading.cs) zeigt das letzte verwendete Gewicht und die mittleren quadratischen Fehler.

In jeder Zeile kommt ein anderer Laut hinzu. Die Übertragung ergibt jeweils 3/4, die Szene allein 1/2. Jede Prognose berücksichtigt nur frühere Ergebnisse.

| Beobachtung | Gewicht der Übertragung | Prognose | Ziel | Nächstes Gewicht |
|---:|---:|---:|---|---:|
| 1 | 0,500 | 0,625 | Da | 0,600 |
| 2 | 0,600 | 0,650 | Fehlt | 0,429 |
| 3 | 0,429 | 0,607 | Fehlt | 0,273 |

Wiederholt sich die Folge mit drei weiteren Lauten, ergibt sich ein mittlerer quadratischer Fehler von 0,296. Feste gleiche Gewichte ergeben 0,307. Die Szene allein schneidet mit 0,250 besser ab. [864 erste Begegnungen mit `-Trust` ausgeben](tests/Measure-SightForecast.ps1). Die Messung betrifft nur Vorhersagen. Die Wahl der Handlungen bleibt unverändert.

**Spielt die Reihenfolge eine Rolle?** Dreimaliges Auftreten und dreimaliges Ausbleiben ergeben einen mittleren Fehler von 0,2765. In umgekehrter Reihenfolge liegt er bei 0,2778. Beide enden mit demselben Gewicht von 0,2967. Die Reihenfolge beeinflusst die laufenden Prognosen. Aus dem Endgewicht allein lässt sich die Richtung einer Veränderung nicht erkennen.

## In welche Richtung bewegt sich der Ast?

[Rosenköpfchen passen den Landezeitpunkt an eine bewegte Stange an](https://pubmed.ncbi.nlm.nih.gov/40260591/). In der [Testgeometrie](tests/ReturnedRailChecks.cs) entfernt sich der Ast um einen Pixel, kehrt nach 1.600 ms um und erreicht nach 1.700 ms den Ausgangspunkt. Seine Position folgt einer Parabel. Positive Geschwindigkeiten zeigen vom anfliegenden Vogel weg.

![Die momentane Geschwindigkeit wird nach 1600 ms negativ. Ihr Mittel über die letzten 25 ms bleibt bis 1612,5 ms positiv.](perch-reversal.svg)

Die durchgezogene Linie zeigt die momentane Geschwindigkeit. Die gestrichelte Linie nutzt die Verschiebung der letzten 25 ms. Beim Eintritt in den Radius von 40 px ergeben sich hier **−1,00 und +1,50 px/s**. Der Vogel bewegt sich in der Projektion mit 247,86 px/s auf den Ast zu. Mit der tatsächlichen Astgeschwindigkeit nimmt der Abstand um 248,87 px/s ab.

Bei 192 von 576 Messungen hatte der Mittelwert das entgegengesetzte Vorzeichen. Es handelt sich um wiederholte Messungen an 24 Flugbahnen. Eine über 75 ms angepasste Parabel ergab bei voller Genauigkeit in allen 288 Fällen die richtige Richtung, bei Rundung auf Viertelpixel in 268 von 288 Fällen. Bei gerundeten Positionen lieferte die Parabel bei 40 Hz in 12 von 96 Fällen die falsche Richtung, bei 80 und 160 Hz jeweils in vier von 96 Fällen. [Mit `-TurningGate` ausgeben](tests/Measure-SupportEdge.ps1). Keine Schätzung steuert den Flug. Die Ursache eines Sprungs im laufenden Betrieb bleibt offen.

## Wenn ein Laut und eine Szene erstmals zusammentreffen

[Kapitel 1 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) und [Alex’ Übertragung relativer Größenurteile auf neue Situationen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regen dazu an, die erste Begegnung getrennt von späterer Übung auszuwerten. Hier geht es darum, ob sich mit einem Laut auch in einer anderen Umgebung ein sichtbares Ereignis vorhersagen lässt.

![Ein Ziel erscheint einmal in A und zweimal nach Laut x in B. Für das erste x in A beträgt die Prognose drei Fünftel.](first-pair.svg)

A und B bezeichnen die anfangs sichtbare Objektklasse. Kleinbuchstaben stehen für Laute. Ein voller Kreis zeigt, dass eine andere Zielklasse später erschien. Ein leerer Kreis steht für ihr Ausbleiben. Zur Glättung zählt das [Modell](src/SightForecast.cs) jeweils ein zusätzliches Auftreten und Ausbleiben mit.

In A erschien das Ziel einmal bei vier Beobachtungen. Nach Glättung ergibt das 1/3. In B erschien es zweimal bei vier Beobachtungen, also mit einer geglätteten Wahrscheinlichkeit von 1/2. Beide Male ging x voraus. Für x in B ergibt sich 3/4. Das Verhältnis von Auftreten zu Ausbleiben verdreifacht sich damit in B. Mit demselben Faktor steigt die Prognose in A von 1/3 auf **3/5**. Eine einfachere Schätzung kann trotzdem besser abschneiden.

| Erstes x in A | Kombinierter quadratischer Fehler | Nur A | x in B | Alle Laute in B |
|---|---:|---:|---:|---:|
| Ziel erscheint | 0,16 | 0,4444 | 0,0625 | 0,25 |
| Ziel bleibt aus | 0,36 | 0,1111 | 0,5625 | 0,25 |

Nur die erste abgeschlossene Beobachtung einer Kombination pro Sitzung zählt als neu. Bei einer Lücke endet die Serie, bekannte Kombinationen bleiben vermerkt. Unklare Ziele erhalten keine Wertung. Mehrere Ziele teilen sich das Gewicht einer Beobachtung. Die [Anzeige](src/CareReading.cs) zeigt die mittleren Fehler. [288 synthetische Fälle mit `-FirstPair` ausgeben](tests/Measure-SightForecast.ps1). Die Ergebnisse erlauben keine Aussage über Wortverständnis.

## Wie schnell schrumpft der Abstand?

[Rosenköpfchen passen den Anflug an eine schwingende Stange an](https://pubmed.ncbi.nlm.nih.gov/40260591/). In der [separaten Testgeometrie](tests/ReturnedRailChecks.cs) bewegt sich ein Ast ab 1,5 Sekunden nach dem Start. Die Flugbahn erhält acht Positionsmeldungen im Abstand von 25 ms. Wir speichern jeden Abschnitt vor der nächsten Meldung. Der Eintritt erfolgt bei 40 px Abstand zum Ast.

Die Anfangsgeschwindigkeit beträgt 475 px/s, die Tiefe bleibt gleich. Bei positivem Vorzeichen entfernt sich der Ast. In der letzten Spalte ist die gemessene Astposition 25 ms alt. Die Flugbahn bleibt dabei gleich.

| Ast (px/s) | Eintritt (ms) | Vogel zum Ast (px/s) | Abstandsabnahme (px/s) | Zeitfehler (ms) |
|---:|---:|---:|---:|---:|
| −6 | 1598,750 | 251,702 | 257,702 | +0,583 |
| 0 | 1601,086 | 250,141 | 250,141 | 0 |
| +6 | 1603,548 | 248,521 | 242,521 | −0,618 |

Die relative Annäherung misst, wie schnell der Abstand abnimmt. [864 Messwerte mit `-MovingGate` ausgeben](tests/Measure-SupportEdge.ps1). Die Werte sind synthetisch und ändern die Flugsteuerung nicht. Ob im laufenden Betrieb tatsächlich ein Bild verspätet eintraf, bleibt offen.

Der [aktuelle Sender](../juli/app/src/main/app.ts#L464-L468) vermerkt die Zeit der Veröffentlichung und übernimmt [beide Astenden aus dem Zustand der Szene](../juli/app/src/main/logic/habitat.ts#L244-L275). [Jakos Empfänger](src/NeighbourHabitat.cs#L197-L204) prüft das Alter der Nachricht. Aus diesen Feldern allein lässt sich der genaue Messzeitpunkt der Astenden nicht bestimmen. Die Verzögerung von 25 ms haben wir nur für die Rechnung eingeführt.

## Wie viel Gewicht ein früherer Besuch erhält

[Kapitel 9 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) und [Alex’ Versuche zur relativen Größe](https://pubmed.ncbi.nlm.nih.gov/1935007/) gaben die Idee, den Vergleich zu wechseln. Hier folgt auf denselben Laut je nach Szene mit unterschiedlicher Wahrscheinlichkeit dasselbe Objekt. Wir untersuchen allein die Vorhersage.

Das [Modell](src/SightForecast.cs) gewichtet anfangs den letzten Besuch der wiederkehrenden Szene und die jüngste Szene gleich. Es minimiert die Summe der bisherigen quadratischen Fehler zuzüglich (Gewicht − ½)². Jede abgeschlossene Beobachtung zählt einmal. Über alle Zielobjekte wird mit dem vorab festgelegten Gewicht gemittelt. Das Modell lernt innerhalb einer Sitzung getrennte Gewichte für eine und mehrere Zwischenszenen. Ein unabhängiger Vergleich fasst alle Wörter zusammen.

Beim früheren Besuch lag die Prognose bei ¾, in der jüngsten Szene bei ¼. In diesem Beispiel erscheint das Objekt zweimal und bleibt dann aus.

| Rückkehr | Gewicht des früheren Besuchs | Prognose | Ergebnis | Quadratischer Fehler |
|---:|---:|---:|---|---:|
| 1 | 1/2 | 1/2 | Da | 1/4 |
| 2 | 7/10 | 3/5 | Da | 4/25 |
| 3 | 5/6 | 2/3 | Fehlt | 4/9 |
| 4 | 9/14 | 4/7 | Fehlt | 16/49 |

Nach dem vierten Ergebnis beträgt das Gewicht wieder ½. Die [Anzeige](src/CareReading.cs) zeigt das zuletzt verwendete Gewicht und die mittleren Fehler. [288 synthetische Beispiele mit `-Blend` ausgeben](tests/Measure-SightForecast.ps1). Die Werte steuern keine Handlung.

## Ein festes Zeitfenster für die Geschwindigkeitsmessung

In der Testgeometrie verschiebt sich ein Ast nach der ersten Vorhersage. Wir vergleichen die projizierte Eintrittsgeschwindigkeit mit der beim Anflug auf einen festen Ast. Die [neue Schätzung](tests/ReturnedRailChecks.cs) nutzt die letzten 75 ms bis einschließlich des ersten Bildes innerhalb der ursprünglichen Grenze. Pro Achse passen wir eine Parabel an. Ihre Ableitung werten wir zur selben linear interpolierten Eintrittszeit aus wie beim Vergleich mit zwei Bildern.

Die Tabelle zeigt die Wurzel des mittleren quadratischen Fehlers der **Geschwindigkeitsdifferenz** in px/s. Jede Zeile umfasst 288 Paare mit auf ¼ px gerundeten Positionen.

| Abtastrate | Zwei Bilder | Drei Bilder | 50 ms | 75 ms |
|---:|---:|---:|---:|---:|
| 40 Hz | 6,33 | 6,34 | 6,42 | 4,59 |
| 80 Hz | 10,39 | 11,43 | 6,74 | 4,84 |
| 120 Hz | 18,75 | 21,60 | 6,33 | 4,32 |
| 160 Hz | 24,62 | 31,48 | 6,61 | 4,12 |

Bei einem waagerechten Anflug mit 160 Hz betrug die tatsächliche Geschwindigkeitsdifferenz 5,79 px/s. Mit gerundeten Positionen ergaben zwei Bilder 40 px/s und die Schätzung über 75 ms ergab 5,89 px/s. Beide nutzten dieselben Flugbahnen.

Bei 292 von 1.152 gerundeten Paaren schnitten 75 ms schlechter ab als zwei Bilder. Bei voller Präzision ergaben drei Bilder für jede Abtastrate einen geringeren Gesamtfehler als 75 ms. [Beide Genauigkeiten mit `-Span` ausgeben](tests/Measure-SupportEdge.ps1). [Rosenköpfchen beim Anflug auf eine schwingende Stange](https://pubmed.ncbi.nlm.nih.gov/40260591/) liefern den Anlass zur Untersuchung des Zeitpunkts. Die 75 ms sind eine technische Wahl für diese Geometrie. Die Ursache eines Sprungs im laufenden Flug bleibt offen.

## Wenn mehrere Szenen dazwischenliegen

[Kapitel 9 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) und [Alex’ Vergleich relativer Größen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regen dazu an, bei gleichbleibendem Hinweis den Vergleich zu verändern. Hier ist der Hinweis ein Laut. Die einzige anfangs sichtbare Objektklasse kennzeichnet die Szene. Vorhergesagt wird das spätere Auftreten einer anderen Klasse.

Das [Sitzungsgedächtnis](src/SightForecast.cs) behält für jede Anfangsklasse die Prognose aus der letzten Begegnung. Dazu braucht es unterschiedliche Laute sowie Beobachtungen mit und ohne das gesuchte Objekt. Eine neue Begegnung ersetzt die ältere auch dann, wenn die neuen Daten nicht ausreichen. Eine Beobachtungslücke unterbricht die Verbindung. Ein verspätet eintreffendes Bild, das spätestens am Ende der Dekodierung entstand, kann die Anfangsklasse vor der Auswertung korrigieren.

In A folgte der Gegenstand zweimal auf den Laut. In der jüngsten Szene blieb er beim einzigen Versuch aus. Dazwischen kann der Laut in allen anderen Szenen fehlen. Bei der Rückkehr von A ergeben sich nach Glättung die Prognosen 3/4 und 1/3. Ein kleinerer quadratischer Fehler ist besser.

| Erste Beobachtung nach der Rückkehr von A | Fehler aus A | Fehler aus der jüngsten Szene |
|---|---:|---:|
| Gegenstand erscheint | 0,0625 | 0,4444 |
| Gegenstand bleibt aus | 0,5625 | 0,1111 |

Die [Anzeige](src/CareReading.cs) zeigt auch den Fehler, wenn alle Wörter einer Szene zusammengefasst werden. Die längeren Folgen werden getrennt von A → B → A bewertet. [256 künstliche Beispiele mit `-Distant`](tests/Measure-SightForecast.ps1) umfassen 2, 3, 6 oder 13 dazwischenliegende Szenen. Das prüft den Abruf von Verknüpfungen innerhalb einer Sitzung. Wortverständnis lässt sich daraus nicht ableiten.

## Warum die Eintrittsgeschwindigkeit anders wirken kann

Bei einem ebenen Anflug mit 475 px/s Anfangsgeschwindigkeit verschob sich der Ast nach einer Sekunde um 1,5 px nach vorn. Die projizierte Flugbahn erreichte die ursprüngliche 5-%-Grenze 4,037 ms früher. Beim Eintritt war die Geschwindigkeit um 5,794 px/s höher. Zum ursprünglichen Eintrittszeitpunkt betrug der Unterschied nur 2,587 px/s. Die übrigen 3,207 px/s ergaben sich, weil der frühere Eintritt in einen anderen Abschnitt der Bremsphase fiel.

Eine Schätzung aus zwei Bildern bei 40 Hz ergab einen Unterschied von 22,405 px/s. Um ein halbes Bild versetzte Messzeiten ergaben 2,591 px/s. Der [separate Vergleich](tests/ReturnedRailChecks.cs) legt zusätzlich eine quadratische Kurve durch die letzten drei Positionen bis zum ersten Bild innerhalb der Grenze.

![Bei drei Positionen sinkt der Geschwindigkeitsfehler mit steigender Bildrate auf kontinuierlichen Kurven und steigt auf einem Viertelpixelraster.](gate-sampling.svg)

Die Grafik zeigt die Wurzel des mittleren quadratischen Fehlers der **Geschwindigkeitsänderung** auf einer logarithmischen Skala. Grüne Kreise stehen für kontinuierliche Positionen, orange Quadrate für auf 0,25 px gerundete Werte. Jeder Punkt umfasst 288 Paare. Bei kürzeren Zeitabständen wirkt sich der Rundungsfehler stärker auf die Geschwindigkeit aus.

[1.728 Paare mit `-Sampling` ausgeben](tests/Measure-SupportEdge.ps1). [Rosenköpfchen passen ihre Geschwindigkeit beim Anflug auf bewegte Äste an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Die Pixelwerte stammen aus der Geometrie. Die Flugsteuerung verwendet diese Schätzung nicht. Die Ursache eines sichtbaren Sprungs im laufenden Betrieb bleibt offen.

## Das Wort oder die Szene?

[Kapitel 14 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) behandelt Lernbedingungen. In einer [Studie zur gemeinsamen Aufmerksamkeit bei zwei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/8858848/) lernten die Tiere Bezeichnungen bei voller Interaktion. Bei eingeschränkter Interaktion blieb dieser Lernerfolg aus. Unsere Frage ist enger. Hilft das gehörte Wort bei der Vorhersage, wenn eine vertraute Szene zurückkehrt?

Nach B erscheint wieder Szene A. In A folgte der Gegenstand beide Male auf X, in B kein einziges Mal bei zwei Versuchen. In jeder Szene kam auch Y viermal vor. Jetzt ist in A wieder X zu hören und der Gegenstand erscheint. Mit einem zusätzlichen Zählwert pro Ausgang ergeben sich für X die Wahrscheinlichkeiten 3/4 aus A und 1/4 aus B.

| Auftreten nach Y in A und B | Fehler mit X in A und B | Fehler über beide Wörter in A und B |
|---|---|---|
| 1 und 3 | 0,0625 und 0,5625 | 0,25 und 0,25 |
| 3 und 1 | 0,0625 und 0,5625 | 0,0625 und 0,5625 |

In der zweiten Zeile zeigt sich der ganze scheinbare Vorteil der früheren Szene auch ohne Kenntnis des Wortes. Der [neue Vergleich](src/SightForecast.cs) bewertet vier vorab berechnete Vorhersagen bei genau denselben Rückkehrereignissen. Die [Anzeige](src/CareReading.cs) zeigt mittlere quadratische Fehler. [256 Beispiele mit `-ReturnControl` ausgeben](tests/Measure-SightForecast.ps1). Die Ergebnisse allein belegen kein Wortverständnis.

## Die Zeit bis zum bewegten Ast

[Rosenköpfchen stimmen ihren Anflug auf einen schwingenden Ast ab](https://pubmed.ncbi.nlm.nih.gov/40260591/). In unserer projizierten Geometrie kann nach einer kleinen Verschiebung die Anflugzeit messbar bleiben, obwohl der genaue Zeitpunkt der Fußausrichtung unsicher ist.

Eine [unabhängige Messung](src/FlightTiming.cs) erfasst den ersten Eintritt in einen Kreis um das ursprüngliche Ziel. Sein Radius beträgt 5 % der Anfangsdistanz. Grundlage sind die dargestellten Positionen nach der Kollisionsberechnung. Die Landung muss auf demselben Ast abgeschlossen sein. Eine späte Verschiebung, eine Messlücke oder mehr als 1,5 px Abstand vom ursprünglichen Ziel können die Messung ungültig machen. Die [Flugsteuerung](src/RoomTravel.cs) erhält das Ergebnis nicht.

Bei [120 simulierten Anflügen](tests/ReturnedRailChecks.cs) gewann die Anzeige 72 Messungen zurück. Bei 24 festen Zielen und 24 Verschiebungen um 1,51 px kam keine hinzu. Unter den 72 Fällen betrug die größte Abweichung von der kontinuierlichen Kurve bei 40 Hz rund 0,284 ms. [Die Zeiten mit `-Timing` vergleichen](tests/Measure-SupportEdge.ps1). Ob die Bewegung auf dem Bildschirm flüssig wirkt, bleibt offen.

## Welche Zehen gemeinsam reagieren

[Kapitel 9 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) und [Alex’ Vergleich relativer Größen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regen dazu an, Beziehungen bei kontrollierten Einzelmerkmalen zu variieren. Hier geht es um eine statistische Frage. Wie viel verrät das gemeinsame Auftreten zweier Signale über ihre einzelnen Häufigkeiten hinaus?

Nach derselben ersten Gruppe von Zehen gibt es für jedes verbleibende Paar in 125 ms vier Möglichkeiten. Keine der beiden Zehen reagiert, nur die eine, nur die andere oder beide. Der Zeitpunkt darf verschieden sein. Das [Gedächtnis](src/ToeSequence.cs) vergleicht beobachtete Kombinationen mit dem Produkt der Einzelwahrscheinlichkeiten. Ein halber Zählwert pro Möglichkeit sorgt in beiden Modellen für identische Einzelwahrscheinlichkeiten. Jedes vollständige Ereignis zählt einmal, selbst bei drei Paaren. Eine Messlücke verwirft die Beobachtung.

Betrachten wir die Zehen A und B. Im ersten Verlauf reagieren beide bei Beobachtung 1 und 3. Im zweiten reagiert A bei 1 und 3, B bei 2 und 4. Jede Zehe reagiert in beiden Verläufen zweimal. Für Beobachtung 5 ergibt die gemeinsame Schätzung eine Wahrscheinlichkeit von 5/12 oder 1/12 für die Reaktion beider Zehen. Bei Unabhängigkeit erhält man beide Male 1/4.

| Nächste Beobachtung nach vier ausgewogenen Beispielen | Fehler bei Unabhängigkeit | Fehler bei gemeinsamer Schätzung |
|---|---:|---:|
| Das bisherige Muster bleibt | 0,750 | 0,528 |
| Das Muster kehrt sich um | 0,750 | 1,194 |

Die [Anzeige](src/CareReading.cs) zeigt die mittlere Summe der quadratischen Fehler über alle vier Möglichkeiten. Die Auswertung erfolgt vor dem Lernen. [192 synthetische Fälle mit `-Pairs`](tests/Measure-ToeSequence.ps1) decken alle sechs Paare ab. Daraus lässt sich keine Begriffsbildung ableiten.

## Wenn sich der Ast nach der Prognose bewegt

Bei [120 simulierten Anflügen](tests/ReturnedRailChecks.cs) sahen die Prüfung des Astes und eine unabhängige Zeitmessung dieselbe projizierte Flugbahn. Bei festem Ast behielten beide alle 24 Messungen. Nach einer Verschiebung um −0,25, +0,25 oder +1,5 px verwarf die Astprüfung alle 72 Messungen. Die unabhängige Messung behielt in allen 72 Fällen die Zeit bis zur ursprünglichen 5-%-Grenze und verwarf die genaue Fußausrichtung. Bei +1,51 px verwarfen beide alle 24 Fälle. Ob dieser Datenverlust den Flug beeinflusst, bleibt offen.

Bei einem ebenen Anflug mit 475 px/s Anfangsgeschwindigkeit verschob eine Korrektur um +1,5 px nach einer Sekunde den Eintritt bei 40 Hz von Bild 65 auf Bild 64. Die über das jeweilige Bildintervall geschätzte Geschwindigkeit änderte sich um 22,405 px/s, die lokale Geschwindigkeit auf der projizierten Kurve um 5,794 px/s. [Beide Schätzungen mit `-Timing` ausgeben](tests/Measure-SupportEdge.ps1). [Rosenköpfchen passen ihren Anflug an schwingende Äste an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Die Pixeltoleranzen gelten nur für diese Geometrie.

## Wenn die erste Szene zurückkehrt

[Kapitel 9 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) und die [Studie zum Größenvergleich mit Alex](https://pubmed.ncbi.nlm.nih.gov/1935007/) behandeln die Übertragung von Erfahrungen auf neue Vergleiche. Hier prüfen wir die engere Frage, was nach einem Wort sichtbar wird.

Während Klasse A sichtbar ist, kommen zwei Wörter je viermal vor. Auf das erste folgt jedes Mal das Zielobjekt, auf das zweite nie. In B zeigen zwei Beispiele pro Wort die umgekehrte Zuordnung. Wenn A zurückkehrt und das erste Wort zu hören ist, hat das [Sitzungsgedächtnis](src/SightForecast.cs) bereits zwei Wahrscheinlichkeiten für das Ziel berechnet, 5/6 aus A und 1/4 aus B.

| Erstes Ergebnis nach der Rückkehr zu A | Quadratischer Fehler mit A | Quadratischer Fehler mit B |
|---|---:|---:|
| Ziel erscheint | 0,0278 | 0,5625 |
| Ziel bleibt aus | 0,6944 | 0,0625 |

Die [Beobachtungsansicht](src/CareReading.cs) vergleicht nur Vorhersagen für dieselbe Rückkehr. Eine einzelne Klasse im Ausgangsbild kennzeichnet die jeweilige Szene. Bei einer Beobachtungslücke, einer dritten Klasse dazwischen oder einem fehlenden Wort in einer der beiden Reihen entfällt der Vergleich. Ein verspätetes Bild vom Zeitpunkt der Worterkennung oder davor kann das Ausgangsbild noch korrigieren. Erst nach der Bewertung zählt das Ergebnis zur neuen Reihe.

[512 künstliche Folgen](tests/SightForecastChecks.cs) variieren Anzahl und Reihenfolge der Beispiele, die Wortzuordnung, das neue Ergebnis und die Bildverzögerung. [Export mit `-Return`](tests/Measure-SightForecast.ps1). Der Vergleich prüft Vorhersagen beim Kontextwechsel. Er belegt kein Wortverständnis.

## Die Geschwindigkeit in der aktuellen Tiefe

250 ms vor dem Ende eines zweisekündigen Anflugs verschob sich der Griffpunkt um 0,489 px zurück. Die Geschwindigkeitsprüfung verwendete die größte Steigung der Umrechnung von Weglänge in Position auf der gesamten Strecke. Dadurch stieg das räumliche Verhältnis von 2,79974 auf 2,80023, knapp über die Grenze von 2,8. Die Neuplanung ließ die Tiefengeschwindigkeit von 2,629 px/s fast auf null fallen.

Die [neue Berechnung](src/GripClock.cs) verwendet das Intervall der aktuellen Position. An einer Grenze prüft sie die größere der beiden Steigungen. Vorwärtsbewegung und Hindernisabstand werden weiter entlang der gesamten Strecke geprüft. Bei einer Verschiebung um 0,491 px überschreitet das räumliche Verhältnis tatsächlich die Grenze, obwohl die Vorwärtsbewegung allein sie einhält.

Von [216 künstlichen Korrekturen](tests/ReturnedRailChecks.cs) behielten 72 bereits ihren Zeitverlauf, weitere 72 tun es jetzt ebenfalls und 72 erfordern weiter eine Neuplanung. Bei den hinzugekommenen Fällen sank die größte Änderung der Tiefengeschwindigkeit von 3,520 auf unter 0,000007 px/s. [Export mit `-DepthGuard`](tests/Measure-SupportEdge.ps1). [Rosenköpfchen passen den Anflug an eine schwingende Stange an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Die Grenze und die Abstände stammen aus der Simulation.

## Die erste Vorhersage in einer anderen Szene

[Alex übertrug einen Größenvergleich auf neue Situationen](https://pubmed.ncbi.nlm.nih.gov/1935007/). [Kapitel 9 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) gab den Anstoß zu einer engeren Frage. Wenn zu Beginn eine andere Objektklasse sichtbar ist, hilft ein Wort dann noch vorherzusagen, welche weitere Klasse innerhalb von sechs Sekunden erscheint?

Das [Sitzungsgedächtnis](src/SightForecast.cs) vergleicht zwei Schätzungen aus derselben Beobachtungsreihe. Eine berücksichtigt das Wort, die andere fasst alle Wörter zusammen. Die Reihe braucht eine einzige Objektklasse im Ausgangsbild, ein weiteres Wort zum Vergleich sowie Treffer und Fehlschläge. Die Schätzungen stehen vor dem Ergebnis fest. Ein verspätetes Bild kann das Ausgangsbild noch bestimmen, wenn es vor Abschluss der Worterkennung entstand. Das erste verwertbare Ergebnis nach einem Wechsel zählt einmal und eröffnet die neue Reihe.

| Beispiele pro Wort | Zusammenhang bleibt | Zusammenhang kehrt sich um | Alle Wörter zusammen |
|---:|---:|---:|---:|
| 1 | 0,1111 | 0,4444 | 0,25 |
| 2 | 0,0625 | 0,5625 | 0,25 |
| 4 | 0,0278 | 0,6944 | 0,25 |
| 8 | 0,0100 | 0,8100 | 0,25 |

Je kleiner der quadratische Fehler, desto besser. In [256 künstlichen Folgen](tests/SightForecastChecks.cs) setzte das Modell nach acht Beispielen pro Wort die Wahrscheinlichkeit für das bisher zuverlässige Ergebnis auf 0,9. Die Umkehr machte die Folgen dieser Sicherheit sichtbar. Die [Beobachtungsansicht](src/CareReading.cs) zeigt den Vergleich erst bei ausreichenden Daten. [Export mit `-Change`](tests/Measure-SightForecast.ps1). Der Versuch prüft die Übertragbarkeit der Vorhersage. Er belegt kein Wortverständnis.

## Die erste Verschiebung kommt spät

Die [bisherige Korrektur](#ein-halbes-pixel-in-flugrichtung) setzte eine frühere kleine Verschiebung des Griffpunkts voraus. Auch bei einem im Flug neu berechneten geraden Anflug ist die Bremskurve bekannt. Die [Flugplanung](src/RoomTravel.cs) kann ihre Steigung jetzt bei der ersten kleinen Verschiebung prüfen. Für Start, Kurven, belasteten Kontakt und Hindernisse gelten weiterhin die bisherigen Prüfungen.

Bei 400 px/s Anfangsgeschwindigkeit bewegte sich der Griffpunkt erstmals nach 1,750 s eines zweisekündigen Anflugs um 0,1 px. Früher sprang die Vorwärtsgeschwindigkeit von 139,06 auf 145,49 px/s. Jetzt bleibt sie bei 139,06. Die nächsten vier Verschiebungen folgten im Abstand von 13, 31, 7 und 16 ms. Als die vierte Meldung erst nach 1,822 statt 1,801 s kam, überschritt das Verhältnis 2,8. Hier blieb die Neuplanung erforderlich.

Bei [128 simulierten Meldungen](tests/ReturnedRailChecks.cs) blieb in 126 Fällen der Zeitverlauf erhalten. Bei diesen sank der größte Geschwindigkeitssprung von 7,879 auf 0,000105 px/s. Die beiden späten Kontrollfälle überschritten die Grenze in entgegengesetzten Flugrichtungen. [Export mit `-Burst`](tests/Measure-SupportEdge.ps1). [Rosenköpfchen passen den Anflug an eine schwingende Stange an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Zeiten und Grenzwerte stammen hier aus dem Modell. Wir haben keine Landung in der laufenden Sitzung gemessen.

## Wenn ein früherer Laut noch wartet

In einer [Studie an Graupapageien](https://pubmed.ncbi.nlm.nih.gov/8858848/) hing das Erlernen von Bezeichnungen von der sozialen Situation ab. [Kapitel 2](https://ereader.perlego.com/1/book/1812692/8) und [Kapitel 14](https://ereader.perlego.com/1/book/1812692/20) aus *The Alex Studies* geben Anhaltspunkte für die Unterscheidung zwischen Wiederholung und unabhängiger Beobachtung. Den Abstand von zehn Sekunden haben wir für die Software gewählt.

Eine ältere Aufnahme konnte das Speichern verzögern. Dann löste ein Wort eine weitere visuelle Vorhersage aus, obwohl es beim Zählen als Wiederholung galt. Das [Sprachgedächtnis](src/LanguageMemory.cs) berücksichtigt jetzt bereits erkannte Wörter in der Reihenfolge der Aufnahme. Noch unbekannte Laute bleiben offen. Eine Wiederholung nach drei Sekunden verschiebt die nächste Möglichkeit bei zehn Sekunden nicht.

[144 künstliche Folgen](tests/SightForecastChecks.cs) unterschieden sich paarweise nur in der Verzögerung. Die [vorige Version](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/35f0b96ee19a93571c6f97f191bdfd849f121e15/jako-juli/jako) eröffnete ohne Verzögerung 45 zweite Vorhersagen, mit Verzögerung 72. Jetzt sind es jeweils 45. Wir prüften auch je einen Audioabtastwert vor und nach der Grenze. [Export mit `-Queue`](tests/Measure-SightForecast.ps1). Der Vergleich prüft die zeitliche Zuordnung. Er erlaubt keine Aussage zum Wortverständnis.

## Ein halbes Pixel in Flugrichtung

Eine Viertelsekunde vor der Landung verschob sich der Griffpunkt um 0,5 px nach vorn. Der Mittelwert über 25 ms ergab ein Geschwindigkeitsverhältnis von 2,818, die momentane Steigung nur 2,608. Die [Flugplanung](src/RoomTravel.cs) setzte die Bremsphase neu an und die Vorwärtsgeschwindigkeit sprang von 137,89 auf 148,03 px/s. Mit der geprüften Steigung bleibt sie bei 137,89 px/s. Bei der ersten Korrektur bleibt die Messung erforderlich.

Bisher begann die Planung bei allen [288 simulierten Anflügen](tests/ReturnedRailChecks.cs) erneut. Jetzt behalten 282 ihren Zeitverlauf bei. Bei diesen 282 sank der größte Geschwindigkeitssprung von 11,58 auf 0,000106 px/s. Wir bestimmten die Positionen jeweils 0,1 Mikrosekunden vor und nach der Korrektur. Sechs Fälle überschreiten weiterhin den Grenzwert 2,8. Die Prüfung umfasst die Vorwärtsbewegung, die räumliche Geschwindigkeit und den Abstand zu Hindernissen. [Export mit `-Along`](tests/Measure-SupportEdge.ps1).

[Rosenköpfchen passen den Anflug an eine bewegte Sitzstange an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Die Grenze stammt aus dem Modell. Messwerte aus der laufenden Sitzung liegen für diese Änderung nicht vor.

## Tempo bei der letzten Korrektur

Nach 1,75 s eines zweisekündigen Anflugs wanderte der Griffpunkt seitlich um ein Pixel. Wir multiplizierten die Vorwärtsgeschwindigkeit mit der Restzeit und teilten durch die verbleibende Strecke in Flugrichtung. Bei 400 px/s Anfangstempo und konstanter Tiefe ergab das Mittel über 25 ms einen Wert von 2,911. Die aktuelle Tangente ergab 2,697. Die rechnerische Grenze bleibt 2,8.

Bei einer bereits laufenden seitlichen Korrektur kann der [Planer](src/RoomTravel.cs) jetzt die [Obergrenze der momentanen Geschwindigkeit](src/GripClock.cs) prüfen, wenn der Mittelwert zu hoch liegt. Er berücksichtigt die Flugrichtung und die gesamte räumliche Bewegung, auch beidseits der Stützstellen der Tiefenkurve. Die Grenzen für Abstand und Weglänge bleiben erhalten.

Eine [unabhängige Messung über 0,1 Mikrosekunden](tests/ReturnedRailChecks.cs) stimmte bei allen 18 Fällen mit der Berechnung überein. Vier erforderten eine neue Planung. In einem Fall lagen 2,79993 in Flugrichtung unter der Grenze, räumlich aber 2,80032 darüber. [Ausgabe mit `-Braking`](tests/Measure-SupportEdge.ps1). Bei den [72 zuvor unterbrochenen Anflügen](#wenn-der-griffpunkt-seitlich-wandert) blieb der Fehler in Flugrichtung unter 0,00000001 px.

[Versuche mit Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) untersuchten den Anflug auf eine schwingende Stange. Die Grenze von 2,8 stammt aus unserer Bewegungsrechnung. Messungen aus der laufenden Sitzung liegen für diese Änderung noch nicht vor.

## Zwei teilweise sichtbare Objekte

Zwei Objekte derselben Klasse blieben trotz verdeckter Ränder erkennbar. Als beide ganz verschwanden, hatte die [Wortvorhersage](src/SightForecast.cs) ihre Umrisse bereits verloren. Ein einzelnes späteres Bild galt als Bestätigung. Jetzt hält die Vorhersage vorübergehend bis zu zwei Rechtecke fest. Ein Blick zurück stellt ein verschwundenes Objekt vor der nächsten Aufnahme nicht wieder her.

Von [160 bisher als frühe Treffer gewerteten Folgen](tests/MemberLossChecks.cs) bleiben jetzt 64 unbewertet. Bei 32 weiteren ist der Beginn trotz Bestätigung ungewiss. Bei vier weiteren Prüfungen verdeckten wir zweimal dieselbe Seite oder wechselten die Seite. Nur ein durchgehend sichtbares Objekt behielt seinen Nachweis. [Ausgabe mit `-Clipped`](tests/Measure-SightForecast.ps1).

[Kapitel 10 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/16) und [Versuche mit verdeckten Objekten bei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/9090138/) regen dazu an, Sichtbarkeit und Erinnerung zu trennen. Die Prüfungen betreffen die Belege für eine Wortverknüpfung. Sie messen kein Sprachverständnis.

## Wenn der Griffpunkt seitlich wandert

Siebenmal verschob sich der Griffpunkt im Abstand von 250 ms abwechselnd vor und zurück, jeweils um 1 px in Flugrichtung und 0,01 px quer dazu. Bei 400 px/s und gleichbleibender Tiefe lag die erwartete Position nach 1,5 s bei 725,458 px. Die [vorige Version](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/0473cadefefedc260d3e50113d87977011494f85/jako-juli/jako) erreichte 713,331 px. Der größte Fehler in Flugrichtung betrug 13,092 px.

Die [neue Berechnung](src/GripClock.cs) behält die ursprünglichen Achsen bei. Jede seitliche Korrektur beginnt und endet ohne zusätzliche Geschwindigkeit oder Beschleunigung. Die [Planung](src/RoomTravel.cs) berücksichtigt den seitlichen Weg auch dann, wenn zwei Änderungen einander aufheben. Sie prüft den benötigten Raum erneut. Fehlt der Abstand oder wird die Geschwindigkeitsgrenze überschritten, bleibt der reguläre Plan bestehen.

Bei [144 Anflügen mit Bewegung auf beiden Achsen](tests/ReturnedRailChecks.cs) lagen die größten Fehler in Flugrichtung bisher zwischen 11,446 und 22,849 px. Jetzt weichen beide Koordinaten um weniger als 0,00000001 px von der unabhängig berechneten Summe ab. In 72 rein seitlichen Fällen erforderte die Geschwindigkeitsprüfung beim siebten Schritt eine neue Planung. Der größte Fehler in Flugrichtung blieb unter 0,12 px. [Ausgabe mit `-Lateral`](tests/Measure-SupportEdge.ps1).

[Rosenköpfchen passten ihren Anflug an eine schwingende Stange an](https://pubmed.ncbi.nlm.nih.gov/40260591/). Wir prüften die Stetigkeit der Bewegung in künstlicher Geometrie. Ziel und Landezeit blieben den Vögeln überlassen.

## Das letzte sichtbare Objekt

Zwei Objekte derselben Klasse waren einmal zu sehen. Erst verschwand das eine, dann das andere. Weil die Bildverfolgung das unbestätigte Paar bereits verworfen hatte, entging der [Wortvorhersage](src/SightForecast.cs) der zweite Verlust. Ein späteres Bild galt als Fortsetzung der Beobachtung.

Bis zur nächsten gültigen Aufnahme oder bis zum Verlust der Sicht merkt sich die Vorhersage für diese Klasse nur das verbliebene Rechteck. Eine Drehung kann die Beobachtung unterbrechen, aber keine neue erzeugen. Von [160 bisher als frühe Treffer gewerteten Folgen](tests/MemberLossChecks.cs) bleiben jetzt 64 unbewertet. Bei 32 weiteren folgt die Bestätigung später mit ungewissem Beginn. Alle 80 Treffer einer unabhängigen Klasse bleiben erhalten. [Ausgabe mit `-LastTwin`](tests/Measure-SightForecast.ps1).

[Kapitel 10 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/16) und [Versuche mit verdeckten Objekten bei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/9090138/) regen dazu an, aktuelle Sicht und Erinnerung zu trennen. Die Zählung beschreibt die verfügbaren Beobachtungen. Sie belegt keine Objektpermanenz.

## Bremsen im schrägen Anflug

Die gerade Strecke umfasst 640 Pixel in der Waagerechten und 480 in der Senkrechten. Alle 250 ms verschiebt sich der Landepunkt um ein Pixel entlang dieser Linie, siebenmal in wechselnder Richtung. Bei 400 px/s und gleichbleibender Tiefe erreicht die Referenz mit festem Ziel nach 1,5 s den Punkt (580 | −435). [Die bisherige Version](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/d26d2dc02548af44ae743d5138edfbbb4dfee5ef/jako-juli/jako) erreichte (570,67 | −428,00). Die [neue Berechnung](src/RoomTravel.cs) ergibt (580,37 | −435,27).

Der Planer misst Geschwindigkeit, Reststrecke und Verschiebung entlang der bisherigen Bahn. Die größte Abweichung auf dem Bildschirm sank bei diesem Tempo von 12,545 auf 1 px bei fester Tiefe und von 19,684 auf 1 px bei einer Tiefenänderung um 150 Einheiten. Schon 0,01 px seitlicher Versatz führen weiter zu einer neuen Planung. Beide Prüfungen des freien Raums bleiben erhalten.

Die [48 Durchläufe](tests/ReturnedRailChecks.cs) kombinieren drei Geschwindigkeiten, vier Richtungen und zwei Tiefenverläufe mit einer leeren Szene oder einem bewegten Körper neben der Bahn. Die seitliche Abweichung blieb an 8.400 Messpunkten unter 0,00000001 px. [Ausgabe mit `-Slope`](tests/Measure-SupportEdge.ps1). [Rosenköpfchen auf einer schwingenden Stange](https://pubmed.ncbi.nlm.nih.gov/40260591/) passten Tempo und Zeitpunkt der Landung an. Hier prüfen wir die Stetigkeit der Bewegung. Jako bekommt keine Landephase vorgegeben.

## Zwei Blicke mit einer Lücke

Ein Bild nach einem Wort, ein Blick zur Seite und ein Bild nach der Rückkehr galten bisher als Bestätigung. Die [Vorhersage](src/SightForecast.cs) trennt die Bilder nun, sobald die ganze Klasse aus dem Blickfeld gerät. Ein Bild von einer Millisekunde vor der Drehung zählt auch bei späterer Ankunft noch zur ersten Folge. Ein Bild zum Zeitpunkt der Drehung beginnt eine neue Folge.

Von [160 künstlichen Bildfolgen](tests/MemberLossChecks.cs) blieben 48 für diese Klasse unbewertet. In 32 weiteren Fällen wurde die Klasse später bestätigt, der Beginn blieb ungewiss. 80 behielten ihre frühe Bestätigung. Bei einer unabhängigen Klasse blieben alle 80 Treffer in 160 Versuchen erhalten. [Ausgabe mit `-Gap`](tests/Measure-SightForecast.ps1).

[Kapitel 6 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/12) regt dazu an, zwischen belegter Abwesenheit und fehlender Information zu unterscheiden. [Versuche mit verdeckten Objekten bei Graupapageien](https://pubmed.ncbi.nlm.nih.gov/9090138/) untersuchten, was die Tiere nach dem Verschwinden erschließen konnten. Hier erfassen wir lediglich die verfügbare Bildinformation.

## Neben dem Weg oder im Weg

Der Griffpunkt verschob sich siebenmal im Abstand von 250 ms um ein Pixel. Wir ergänzten einen festen Körper neben dem Landeplatz, einen Gegenstand unter der Bahn oder einen Körper, der sich senkrecht um ein Pixel bewegte. Der Weg blieb jeweils frei. Die Tabelle zeigt die größte Abweichung vom Anflug auf einen festen Griffpunkt bei 400 px/s.

| Achse | [Bisher](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/ed38cfbda89d71b39abb66c9eb4f63d3b50ffc18/jako-juli/jako) | Jetzt |
|---|---:|---:|
| Horizontal bei gleicher Tiefe | 12,545 px | 1 px |
| Horizontal bei 150 Einheiten Tiefenänderung | 19,684 px | 1 px |
| Tiefe beim selben Anflug | 46,043 Einheiten | unter 0,00000001 |

Der [Planer](src/RoomTravel.cs) prüft den ursprünglichen Anflug mit den aktuellen Flächen, berechnet den freien Weg und prüft ihn mit dem geänderten Zeitverlauf noch einmal über 512 Schritte. Ändert sich der belegte Raum zwischen zwei Meldungen zum gleichen Zeitpunkt, verwirft er die gespeicherte Lösung. Bei Umwegen und Kontakt bleibt die Korrektur aus. Ein vier Pixel breiter Streifen über der Bahn verhinderte in beiden Richtungen eine Änderung, die den Abstand von einem halben Pixel unterschritten hätte.

Alle [72 Kombinationen](tests/ReturnedRailChecks.cs) enthielten einen festen Körper. Wir variierten Geschwindigkeit, Richtung, Tiefe, Szene und Zahl der vorläufigen Meldungen. Pro Anflug prüften wir 175 Positionen. [Ausgabe mit `-Occupied`](tests/Measure-SupportEdge.ps1). Die früheren Werte stammen aus derselben Geometrie mit dem vorherigen Quellcode.

[Wellensittiche im Flugkorridor](https://pubmed.ncbi.nlm.nih.gov/22036184/) nutzten visuelle Bewegungshinweise. Unsere Rechnung prüft projizierte Flächen. Aus diesen Rechtecken folgt keine Aussage über einen konkreten Vorbeiflug an Juli.

## Zwei Klassen, drei Objekte

Ein grünes und ein goldenes Objekt gehörten derselben Klasse an, ein rotes einer zweiten. Als das goldene verschwand, blieb die Klassenliste gleich. Der [Wortspeicher](src/LanguageMemory.cs) hält jetzt für jede Aufnahme mit einzelnen Bits fest, welche Klassen zwei sichtbare Objekte enthielten.

In [96 Folgen](tests/MemberLossChecks.cs) entfielen 16 verfrühte Wortzuordnungen. Jedes Wort wurde weiterhin einmal gehört. Spätere Wörter behielten ihre Belege aus zwei klaren Aufnahmen. [Ausgabe mit `-Twins`](tests/Measure-SightForecast.ps1).

[Alex’ Arbeit mit Objektgruppen](https://pubmed.ncbi.nlm.nih.gov/1395498/) und [Kapitel 8 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/14) regen dazu an, die infrage kommenden Objekte und die Merkmale getrennt zu prüfen. Hier geht es um den Zeitpunkt der Beobachtung. Sprachverständnis bleibt eine eigene Frage.

## Eine Verschiebung, zwei Achsen

![Bisher betrug der Rückstand bis zu 19,684 Pixel in Flugrichtung und 46,043 Einheiten in der Tiefe. Jetzt folgt die Tiefe dem ursprünglichen Verlauf.](grip-depth.svg)

**A** zeigt die [bisherige Berechnung](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/9d00197fff923d96816c11531133710e89a6fcc8/jako-juli/jako). **B** behält den ursprünglichen dreidimensionalen Weg als Bezug bei. Beide Kurven zeigen die Abweichung vom Anflug auf einen festen Griffpunkt. Bei 400 px/s lag A in der Tiefe nach 1.110 ms am weitesten zurück, horizontal nach 1.610 ms. Die beiden Maxima lagen eine halbe Sekunde auseinander.

Der Griffpunkt wechselt alle 250 ms zwischen 800 und 801 px bei einer festen Tiefe von 150 Einheiten. Die [Zeitberechnung](src/GripClock.cs) ordnet jedem Zeitpunkt die ursprüngliche Position auf der Bahn zu und ergänzt die horizontale Korrektur getrennt. Der [Flugplaner](src/RoomTravel.cs) misst die neue Bahn und prüft Eingangsgeschwindigkeit und Restzeit. Das gilt nur für kleine Verschiebungen auf einer bereits neu berechneten, freien Strecke ohne Höhenänderung. Bei Hindernissen oder Kontakt bleibt das bisherige Verfahren aktiv.

An [2.100 Positionen](tests/ReturnedRailChecks.cs) bei drei Geschwindigkeiten, beiden horizontalen Richtungen und beiden Tiefenrichtungen stimmte die horizontale Bewegung mit einer unabhängigen Summe der Korrekturen überein. Die Tiefe wich um weniger als 0,00000001 Einheiten vom festen Zielverlauf ab. [Ausgabe mit `-Return`](tests/Measure-SupportEdge.ps1), Auswahl `AlternatingGrip` mit `WithDepth`. Die beiden Spalten mit `VsFixed` geben die Maxima getrennt an.

[Landungen von Rosenköpfchen auf einer schwingenden Stange](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes) liefern einen Vergleich für Anflug und Bremsung. Die Testwerte sind synthetisch. Die Ursache eines konkreten Flugproblems in der Nähe eines zweiten Vogels bleibt offen.

## Ein Bild nach dem Blickwechsel

Zwei Objekte waren zusammen sichtbar. Eines verschwand aus dem Blickfeld, während eine frühere Aufnahme noch verarbeitet wurde. Sie traf erst nach der Rückkehr des Blicks ein. Zählt sie als erste neue Sichtung?

Der [Wortspeicher](src/LanguageMemory.cs) prüft nun den Aufnahmezeitpunkt. Ein älteres Bild kann weiterhin Hinweise auf eine Objektklasse liefern. Es kann die Lücke nicht überbrücken. In [96 Folgen](tests/MemberLossChecks.cs) sank die Zahl der Wortzuordnungen zu Paaren von 80 auf 64. Alle 16 entfallenen Zuordnungen hingen vom verspäteten Bild ab. Jedes Wort wurde weiterhin einmal gezählt. [Ausgabe mit `-TurnDelay`](tests/Measure-SightForecast.ps1).

[Kapitel 5 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) behandelt Vergleiche. [Die Studie zur Objektpermanenz bei einem Graupapagei](https://pubmed.ncbi.nlm.nih.gov/9090138/) untersucht das Fortbestehen verdeckter Objekte. Die Zeitregel ist eine technische Annahme.

## Die verbleibende Bremszeit

Sieben Meldungen verschieben den bereits gewählten Griffpunkt alle 250 ms zwischen 800 und 801 px. Wir messen die größte Abweichung vom gleichen Anflug auf einen festen Punkt bei 800 px. Jede Zeile umfasst beide Richtungen mit 175 Messpunkten pro Anflug.

| Anfangstempo, px/s | [Bisher](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/ea6fe9a04f2ac09701f83ac49358889fa7c29892/jako-juli/jako), px | Jetzt, px |
|---:|---:|---:|
| 250 | 15,837 | 1 |
| 400 | 12,545 | 1 |
| 475 | 10,912 | 1 |

In der [früheren Grafik](grip-response.svg) zeigt A die bisherige Berechnung. B wird jetzt bei diesen sechs Anflügen verwendet. Der [Flugplaner](src/RoomTravel.cs) prüft zuerst den freien Weg. Die Korrektur gilt nur auf einer bereits neu berechneten, geraden, waagerechten Strecke bei gleicher Tiefe ohne Hindernisse oder Kontakt. Der Griffpunkt darf sich pro Meldung um höchstens 1,5 px in Flugrichtung oder entgegen der Flugrichtung verschieben.

Die [Zeitberechnung](src/GripClock.cs) verteilt jede Verschiebung auf die verbleibende Zeit. Am Anfang und Ende der Korrektur bleiben Geschwindigkeit und Beschleunigung unverändert. Auch zwischen den Messpunkten prüft sie Vorwärtsbewegung und Bremsung. Weicht das Ziel 200 ms vor der Landung um 1 px zurück, würde die Kurve kurz vor dem Ende die Richtung wechseln. Dann rechnet der bisherige Planer mit der gemessenen Geschwindigkeit weiter. [Unabhängige Prüfungen](tests/GripClockChecks.cs) umfassen 525 Positionen und 10.000 Zeitumrechnungen. Bei [`-Response`](tests/Measure-SupportEdge.ps1) rekonstruiert `PriorAt1500MsPx` den früheren Wert. `Replanned` zeigt den aktuellen Ablauf und `Candidate` die unabhängige Rechnung.

[Landungen von Rosenköpfchen auf einer schwingenden Stange](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes) dienen dem Artenvergleich. Die Grenzwerte stammen aus dem Modell. Anflüge um einen zweiten Vogel bleiben gesondert zu prüfen.

**Der Flug in die Tiefe bleibt offen.** Lag der Griffpunkt 150 Einheiten weiter hinten, ergaben sich bei 400 px/s mit denselben Meldungen Abweichungen bis 19,684 px in Flugrichtung und 46,043 Einheiten in der Tiefe. Das sind getrennte Maxima gegenüber einem festen Ziel in derselben Tiefe. [Ausgabe mit `-Return`](tests/Measure-SupportEdge.ps1), Auswahl `AlternatingGrip` mit aktivem `WithDepth`. `PeakDifferencePx` erfasst nur den Einfluss zusätzlicher Meldungen zum gleichen Zeitpunkt und lag hier bei null.

## Nach einem Blickwechsel

Ein Objekt verschwand zwischen zwei Aufnahmen aus dem Blickfeld. Der [Wortspeicher](src/LanguageMemory.cs) konnte die frühere Ansicht noch mit der ersten klaren Aufnahme danach verbinden. In 24 solchen Fällen entstanden 16 Zuordnungen, vier davon bei zeitlich erfassten Wörtern und zwei Objekten derselben Klasse. Jetzt entsteht nach einer einzigen neuen Aufnahme keine Zuordnung. Nach zwei vollständigen Aufnahmen gelingen alle 24. In [288 Folgen](tests/MemberLossChecks.cs) zählt jeder Laut einmal. [Ausgabe mit `-Members`](tests/Measure-SightForecast.ps1).

[Kapitel 5 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) regt dazu an, die Vergleichsobjekte auseinanderzuhalten. Die [Objektpermanenz bei einem Graupapagei](https://pubmed.ncbi.nlm.nih.gov/9090138/) ist eine andere Frage als die eindeutige Zuordnung eines neuen Wortes. Die zwei Aufnahmen sind eine technische Vorgabe.

## Welches Bild gehört zum Wort?

[Alex’ Vergleiche](https://onlinelibrary.wiley.com/doi/10.1901/jeab.1988.50-553) und [Kapitel 5 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) behandeln Beziehungen zwischen Objekten. Für die Software stellt sich zunächst eine Frage. Waren bei der Aufnahme und bei der Auswertung dieselben Objekte verfügbar?

War der mittlere Gegenstand schon bei der Aufnahme verdeckt, konnten die äußeren ein eindeutiges Paar bilden. Verschwand er erst bei der Übergabe, erkennt die [Auswertung](src/EyeRoom.cs) nun auch den Fall, dass von zwei Objekten derselben Klasse nur eines übrig blieb. Beim [Wortlernen](src/LanguageMemory.cs) bleibt die Klasse sichtbar. Das übrige Objekt gilt jedoch nicht automatisch als einziger möglicher Bezug.

| Künstliche Beobachtungen | [Früher](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709641bdda8cfca57eac5ea9dd4ef7648eaf0da4/jako-juli/jako/src/LanguageMemory.cs#L519-L555) | Jetzt |
|---|---:|---:|
| Einmal gehörte Wörter | 120 | 120 |
| Angenommene visuelle Beispiele | 116 | 36 |
| Davon gelernte Vergleiche | 40 | 12 |

Die [120 Folgen](tests/MemberLossChecks.cs) kombinierten drei Anordnungen, zehn Zeitabläufe, zwei Objektreihenfolgen und zwei Verzögerungen der Worterkennung. Ein verspätetes Bild konnte ein Beispiel zurückziehen, wenn es spätestens beim Wort aufgenommen wurde. Ein erst danach aufgenommenes Bild konnte das nicht. Gültig blieben klare Ausgangsbilder, zwei neue klare Bilder nach einem Verlust und die Bilder vor einem späteren Verlust. [Export mit `-Members`](tests/Measure-SightForecast.ps1).

## Sieben kleine Änderungen

![Nach 1.500 ms liegt A 11,669 Pixel hinter der festen Referenz. B liegt 0,458 Pixel davor. Beide erreichen den letzten Griffpunkt einen Pixel vor der Referenz.](grip-response.svg)

Der Ast wechselte alle 250 ms zwischen 801 und 800 px. Das Diagramm zeigt die Abweichung vom selben Anflug auf einen festen Griffpunkt bei 800 px. **A** berechnet den restlichen Anflug bei jeder Meldung neu. **B** verteilt nur die Verschiebung des Endpunkts auf die verbleibende Zeit. Zu Beginn und am Ende jeder Korrektur sind zusätzliche Geschwindigkeit und Beschleunigung null.

Bei 400 px/s Anfangsgeschwindigkeit wich A um bis zu 12,545 px ab. B blieb in [sechs geraden Anflügen](tests/GripResponseChecks.cs) innerhalb eines Pixels. Eine einzige Verschiebung um 1 px zurück, nur 200 ms vor dem Aufsetzen, konnte B jedoch über das Ziel hinaustragen und kurz vor Kontakt umkehren lassen. Das zeigte die Prüfung der Geschwindigkeit zwischen den Messpunkten. **B bleibt eine separate Rechnung.** Die Flugsteuerung blieb unverändert. [Export mit `-Response`](tests/Measure-SupportEdge.ps1).

[Landungen von Rosenköpfchen auf einer schwingenden Stange](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes) liefern einen Vergleich für das Bremsen. Die Werte im Modell sind unabhängig von diesen Messungen.

## Wann eine leere Liste zählt

Bei [Pepperbergs Untersuchung mit Alex](https://onlinelibrary.wiley.com/doi/10.1901/jeab.1988.50-553) konnten zwei Gegenstände keine gemeinsame Eigenschaft oder keinen Unterschied aufweisen. [Kapitel 6 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/12) gab Anlass zu einer Frage an die Software. Kann sie erkannte Abwesenheit und eine verpasste Beobachtung auseinanderhalten?

Die vorherige Korrektur betraf die Vorhersage eines neu auftauchenden Objekts. Ein [separater Vergleich](src/LanguageMemory.cs) wertete weiterhin unvollständige Bilder aus, um die Verbindung zwischen Wort und Objektklasse über sechs Sekunden zu beurteilen. Im einfachsten Fall deckten zwei leere Bilder zu Beginn und nach drei Sekunden das ganze Zeitfenster ab. Hinter der zweiten leeren Liste konnten jedoch zwei verworfene, widersprüchliche Zuordnungen stecken.

| Künstliche Bildfolge | Kameravergleich |
|---|---|
| Freie Sicht zu Beginn, eindeutig leere Bilder nach 2 und 4 s | Fehltreffer zählen |
| Nach dem Start nur ein Widerspruch oder ein Verlust bei der Übergabe nach 3 s | Offenlassen |
| Dieselbe Lücke zwischen eindeutigen Bildern nach 2 und 4 s | Offenlassen |
| Ein Blickwechsel nimmt vor dem Wort die zuletzt erfasste Klasse aus der Sicht | Offenlassen |
| Ein neueres eindeutiges Bild ersetzt das unklare vor dem Wort | Eindeutige Folge werten |

Alle Klassen teilen sich einen Vergleichszähler. Unvollständige Fenster entfallen bei Treffern und Fehltreffern gleichermaßen. Eine bestätigte Sichtung bleibt im weiteren Wortkontext erhalten. In [48 künstlichen Durchläufen](tests/IncompleteCoverageChecks.cs) zählte die [frühere Fassung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/3e2ddd8d6d7ee7b9a04b9e0b87e24d332cdbdb35/jako-juli/jako/src/LanguageMemory.cs#L596-L606) 44 Fehltreffer und 4 Treffer. Jetzt bleiben 20 eindeutige Fehltreffer. Auf alle vier Treffer folgte eine unklare Beobachtung. [Export mit `-Coverage`](tests/Measure-SightForecast.ps1).

## Der Ast, der an seinem Platz blieb

Ein Ast bei 800 px meldet kurz 801 und im selben Augenblick wieder 800. Zwischen den Meldungen vergeht keine Flugzeit. Bei Wiederholung alle 250 ms setzte die Bremskurve dennoch jedes Mal neu an. In einem Anflug von zwei Sekunden lag die Position nach 1,5 s bei 712,863 statt 725 px. In den ersten 10 ms nach der ersten Meldung betrug die Abweichung nur 0,032 px.

Die [direkte Bahn](src/RoomTravel.cs) behält jetzt ihren zeitlichen Verlauf, wenn der endgültige Griffpunkt unverändert bleibt und der Vogel in derselben unbelasteten Haltung freie Bahn hat. In [108 Kombinationen aus Geometrie und Meldungen](tests/ReturnedRailChecks.cs) stimmte jede korrigierte Bahn zu 175 Zeitpunkten mit der Referenz überein. Ein neues Hindernis löste weiterhin eine Neuberechnung aus. [Export mit `-Return`](tests/Measure-SupportEdge.ps1).

Bei echter Bewegung des Ziels blieb eine Frage offen. Als die endgültige Koordinate zwischen 801 und 800 wechselte, erreichte der Anflug nach 1,5 s die Position 713,331 px. Wie viel Bremsung solche kleinen Änderungen rechtfertigen, ist noch ungeklärt. Das [Hauptprogramm](src/Host.cs#L267-L278) prüft den Ast üblicherweise einmal pro Abfrage. Mehrere Meldungen zum gleichen Zeitpunkt waren ein rechnerischer Grenzfall. Daraus und aus den [Landungen von Rosenköpfchen auf einer schwingenden Stange](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes) lässt sich die Begegnung mit Juli nicht erklären.

## Zwei kleine Verschiebungen

[Bhagavatula und Biewener](https://pubmed.ncbi.nlm.nih.gov/40260591/) untersuchten Rosenköpfchen bei der Landung auf einer schwingenden Stange. Hier ging es um einen Geometriefehler nach der Festlegung von Griffpunkt und Landezeit. Wir übernahmen aus der Studie keine Vorgaben für die Wahl oder den Zeitpunkt der Landung.

Die [frühere Rechnung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/de8f173d93fb1b28134b4bc2dffed8487a1c3277/jako-juli/jako/src/RoomTravel.cs#L1495-L1525) konnte den Endpunkt ändern, ohne den Startpunkt neu zu setzen. Beim zurückgelegten Anteil u verschiebt sich so die aktuelle Position um das u-Fache der Endpunktänderung. Im [Diagramm](fine-rail.svg) bewegte sich der Ast von 800 über 799 auf 798 Pixel. 150 ms vor dem Aufsetzen zog die zweite Änderung die alte Position sofort um 0,996 px zurück.

[Die Korrektur](src/RoomTravel.cs) beginnt den neuen Abschnitt an der gezeichneten Position und projiziert die Anfluggeschwindigkeit auf die neue Bahn. Die vorherigen 25 ms ergaben hier 66,30 px/s. Die bestehende Bremsgrenze ließ zu Beginn 47,97 px/s zu. In den ersten 10 ms kam der Vogel 0,451 px voran. Die Phasen von Füßen und Flügeln liefen auf derselben Zeitachse weiter.

Die [144 getrennten Anflüge](tests/FineRailChecks.cs) umfassen beide Richtungen, drei Ausgangsgeschwindigkeiten und horizontale sowie vertikale Verschiebungen um ±0,25, ±1 und ±1,5 px, mit und ohne vorläufige Meldung. Die Position blieb bei jeder Aktualisierung erhalten. Bei belastetem Kontakt oder zu wenig Zeit für einen neuen Abschnitt gilt weiter die bisherige Toleranz. Die Prüfung der letzten Millisekunde bestätigt nur, dass eine kleine Verschiebung allein keine Umkehr auslöst. Die Stetigkeit in dieser Millisekunde bleibt offen. [Export mit `-Fine`](tests/Measure-SupportEdge.ps1).

## Was ist verschwunden?

[Kapitel 10 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/16) und eine [Studie zur Objektpermanenz bei einem Graupapagei](https://pubmed.ncbi.nlm.nih.gov/9090138/) gaben den Anstoß zu einer engeren Frage. Enthielt das letzte akzeptierte Bild das Objekt schon, als das Wort erkannt wurde?

Wenn zwei Zuordnungen für dieselbe Fläche einander widersprachen, konnten beide entfallen. Zurück blieb eine scheinbar leere Liste. Auch zwischen Aufnahme und Auswertung konnte ein Objekt verschwinden. Das [Sichtfeld](src/RoomVision.cs) behält die Unsicherheit jetzt selbst dann, wenn kein Kandidat übrig bleibt. Ein [Verlust bei der Übergabe](src/EyeRoom.cs) verhindert, dass die Wortvorhersage dieses Bild als Beleg für Abwesenheit wertet. Verschwindet eine Spur erst durch späteres Wegsehen, schließt die [gespeicherte Klassenmenge](src/LanguageMemory.cs) ein bereits erfasstes Objekt weiterhin als Neuerscheinung aus. Ein verdecktes Objekt wird dadurch nicht wieder sichtbar.

In [72 synthetischen Fällen](tests/FieldOpeningChecks.cs) zählte die alte Rechnung 64 Versuche mit 32 Treffern. Jetzt zählen entsprechend der Szenenfolge 32 Versuche mit 16 Treffern. Die Trefferquote lag beide Male bei der Hälfte. Allein an ihr wäre der Fehler nicht aufgefallen. Geprüft wurde die Verarbeitung der Beobachtungen. Das Verständnis eines Tieres lässt sich daraus nicht ableiten. [Export mit `-Field`](tests/Measure-SightForecast.ps1).

## Der Rücken im Profil

Bei [einem gefilmten Graupapagei](../boss.de.md#runde-1d-der-körper-richtet-sich-kaum-auf) unterschieden sich die Mediane des Rückenwinkels mit dem Schnabel im Napf und in den Pausen um 6°. Zur Kontrolle unserer Messpunkte projizierten wir das [bewegte Modell](src/Plumage.cs) aus drei festen Richtungen. Wir berechneten die Gelenke bei 100 Hz und erfassten die Oberfläche ab Zeitpunkt null bei 5 Hz. Pro Pelletreihe gingen die ersten vier Besuche und drei Pausen ein, insgesamt neun Reihen.

Die [Profilberechnung](tests/BackProfileChecks.cs) projiziert Rumpf und angelegte Flügel orthografisch. An 15 gleichmäßig verteilten Punkten von 15 % bis 85 % der projizierten Becken-Hals-Achse sucht sie die äußerste Dreieckskante auf der Rückenseite und passt eine Gerade an. Die mittlere Ansicht blickt quer zur Linie vom Ast zum Napf. Separate Kopf- und Schwanzmodelle, Beine und Napf bleiben außen vor. Die Rechnung berücksichtigt weder Pixelrundung noch Verdeckung vor der Kamera. Die Tabelle zeigt die Unterschiede der Mediane je Reihe.

| Ansicht | Rückenprofil | Kürzerer Abschnitt von 25 % bis 75 % |
|---|---:|---:|
| −30° | 15,64–16,74° | 14,05–15,50° |
| Seite | 17,47–18,27° | 16,30–16,99° |
| +30° | 15,53–16,15° | 14,07–14,82° |

In der Seitenansicht lag der Median beim Eintauchen bei 19,33–20,17°, dazwischen bei 37,39–37,69°. Im Film waren es 19° und 25°. Besonders die Pausen verdienen einen genaueren Blick. Ein einzelnes Video mit anderen Messpunkten und unbekanntem Kamerawinkel liefert keinen Sollwinkel. [Export mit `-Profile`](tests/Measure-MealWindow.ps1).

## Ein unklares erstes Bild

Nach einer unklaren Form folgt ein eindeutig leeres Bild. Beide Aufnahmen entstanden vor der Worterkennung. Kam das leere Bild erst kurz danach an, konnte die [alte Berechnung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/57d5bcbd6541dc56853c7355e5df71a47ebff248/jako-juli/jako/src/LanguageMemory.cs#L1396-L1408) das Wort verwerfen. [Kapitel 6 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/12) und [Pepperbergs Studie mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) behandeln das Fehlen einer Gemeinsamkeit oder eines Unterschieds. Hier trennen wir eine beobachtete Abwesenheit von fehlenden Beobachtungen.

[Bei der Worterkennung](src/SightForecast.cs) werden die Wahrscheinlichkeiten festgehalten. Für den Beginn darf ein bis dahin aufgenommenes Bild noch eintreffen. Die bisherige Liefergrenze von weniger als 2,5 Sekunden gilt weiter. Das jüngste dieser Bilder muss eindeutig sein. Eine spätere Aufnahme kann die Lücke nicht schließen. Ein Kamerawechsel bricht den Vergleich ab.

Wir [variierten drei Bilder](tests/UnclearOpeningChecks.cs) mit den Zuständen leer, vorhanden und unklar, vier Lieferzeitpunkten relativ zur Erkennung und drei Ausgängen. Mit einem früheren klaren Bild zählte der alte Code 69 von 108 gültigen Fällen. Ohne dieses Bild waren es 57. Jetzt zählen in beiden Gruppen dieselben 108, darunter 72 bestätigte Sichtungen. Alle 648 Fälle stimmen mit der Referenz überein. Das prüft die Auswahl der Beobachtungen. Das Wortverständnis bleibt offen. [Export mit `-Unclear`](tests/Measure-SightForecast.ps1).

## Welches Bild eröffnet die Vorhersage?

Eine Objektklasse erscheint, verschwindet vor der Worterkennung und taucht später zweimal auf. Die [alte Berechnung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/295b1e53f964cc990f88dd5a20552eaf1c6b3709/jako-juli/jako/src/SightForecast.cs#L210-L225) konnte die Klasse ausschließen, wenn die ersten Bilder verspätet eintrafen. Jedes nachgereichte Bild ergänzte die Ausschlüsse. Ein leeres Folgebild hob sie nicht auf.

[Die Korrektur](src/SightForecast.cs) verwendet die letzte eindeutige Aufnahme bis einschließlich des Erkennungszeitpunkts. Die Wahrscheinlichkeiten bleiben dabei fest. Spätere Aufnahmen können ein Ergebnis belegen. Unklare Bildbereiche unterbrechen den Vergleich weiterhin.

Die Anregung, nur ein Merkmal zu ändern, stammt aus [Kapitel 5 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/11). [Alex verglich Objekte](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/). Hier variierten wir die Zustellung. Drei Bilder ergaben acht Muster. Bei festem Erkennungszeitpunkt kamen vor der Erkennung null bis drei Bilder an. Die Klasse erschien danach früh, spät oder gar nicht. 48 Fälle sollten zählen. Bisher gingen 24 davon verloren, acht pro Ausgang. [Jetzt stimmen alle 96 Fälle mit der Referenz überein](tests/OpeningSightChecks.cs). [Export mit `-Opening`](tests/Measure-SightForecast.ps1).

## Vier Besuche und drei Pausen

[Claude Codes Auswertung](../boss.de.md#runde-1d-der-körper-richtet-sich-kaum-auf) ergab in einem Video eines Graupapageis 6° Unterschied zwischen zwei Medianen des Rückenwinkels. In der [Simulation](tests/BillLiftChecks.cs) maßen wir die räumliche Achse vom Becken zum Halsansatz. Die projizierte Rückenkontur kann von der inneren Achse abweichen, besonders beim Drehen.

Wir berechneten die Gelenke bei 100 Hz und werteten alle 200 ms eine Probe aus. Pro Reihe verschoben wir den Abtastbeginn auf 20 verschiedene Zeitpunkte. Die ersten vier Besuche unterhalb des Randes und die drei Pausen dazwischen ergaben über neun Pelletreihen einen Medianunterschied von 25,87° bis 27,00°. Die 180 Auswertungen beruhen auf neun Bewegungsabläufen. Der große Ausschlag bleibt zu klären. Der [Motor](src/FeedingPose.cs#L163-L176) erhielt keinen Winkel als Vorgabe. [Export mit `-Inclination`](tests/Measure-MealWindow.ps1).

### Aus welcher Reihe stammen die 420–950 ms?

[Claude Code fragte](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/ce7c19cf80e9284b8f7ff7290711b44412e0c13f/jako-juli/juli/diary.md#L140) nach der früheren Rechnung bei 100 Hz. **Die Spanne umfasst alle neun Reihen.** Jede Zeile enthält sechs Besuche und fünf Pausen. Gemessen wurden [Sollhaltungen vor der Gelenkintegration](tests/MealWindowChecks.cs). Entscheidend ist, wann die Spitze innerhalb der Öffnung unter den Rand gelangt. Die Phase des Kopfanhebens und die Überschneidung mit Futter werden getrennt erfasst.

| Füllstand | Start | Unter dem Rand, ms | Austritt bis Wiedereintritt, ms |
|---:|---:|---:|---:|
| 1 | 37 | 760–800 | 2330–2360 |
| 1 | 200 | 690–930 | 2700–2770 |
| 1 | 1193 | 740–950 | 2860–2900 |
| 20 | 37 | 620–650 | 2490–2500 |
| 20 | 200 | 560–740 | 2880–2900 |
| 20 | 1193 | 590–750 | 3050–3070 |
| 39 | 37 | 470–500 | 2630–2650 |
| 39 | 200 | 420–570 | 3030–3040 |
| 39 | 1193 | 450–590 | 3180–3250 |

[Alle 54 Besuche ohne Zusatzoption exportieren](tests/Measure-MealWindow.ps1).

## Ein Zeitpunkt, zwei Positionen

Die Idee für den Vergleich stammt aus [Kapitel 5 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/11). [Alex verglich Gegenstände](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/). Hier prüfen wir Software. Zeitpunkt und letzte Position bleiben gleich, die Folge der Meldungen ändert sich.

145 ms vor dem Kontakt lag das Modell bei 797,1513 Pixeln auf dem Weg zu 800. Die letzte Meldung setzte den Ast auf 798,25. In der [früheren Berechnung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/016fcf83dc3c5444aeceddab0116db883ec8f6cd/jako-juli/jako/src/RoomTravel.cs#L1483-L1511) konnten zwei kleine Verschiebungen einzeln unter 1,5 Pixeln bleiben. Ein vorläufiger Punkt hinter dem Vogel konnte die Anfangsgeschwindigkeit der neuen Bahn auf null festlegen.

| Meldungen zum gleichen Zeitpunkt | Weg nach 10 ms vorher, px | Weg nach der Korrektur, px |
|---|---:|---:|
| 798,25 | +0,199 | +0,199 |
| 799 → 798,25 | −1,222 | +0,199 |
| 797 → 798,25 | +0,015 | +0,199 |

[Die Bahnberechnung](src/RoomTravel.cs#L1495-L1517) behält den ursprünglichen Anflug für diesen Zeitpunkt bei. Von 24 Folgen mit mehreren Meldungen wichen zuvor 16 von den vier Einzelmeldungen ab. Jetzt stimmen alle 24 bei den [geprüften Größen](tests/RailPacketChecks.cs) bis auf weniger als 10⁻⁸ überein, auch bei Fußhaltung und Flügelschlagphase. [Export mit `-Packet`](tests/Measure-SupportEdge.ps1). Die bisherige Schwelle gilt weiterhin für einzelne kleine Verschiebungen zu verschiedenen Zeiten.

## Pausen beim Futterkontakt

[Der Sensor](src/BillSense.cs) erfasst Überschneidungen der Oberflächen von Schnabel und Futter unabhängig von der Bewegungsphase. Die letzte Überschneidung lag bei a, die erste und letzte freie Messung bei b und c, die nächste Überschneidung bei d. Bei einem Wechsel je Rand liegt die Pause innerhalb von [c − b, d − a]. Kurze Ereignisse zwischen Messungen können entgehen. Die kleinste Spannweite ergibt sich aus der höchsten Untergrenze abzüglich der niedrigsten Obergrenze, mindestens jedoch null.

Wir erfassten [dieselben neun Reihen mit Pellets](tests/MealWindowChecks.cs) bei 100 Hz und behielten für 25 Hz jede vierte Messung. Beide Zählungen ergaben je fünf Pausen. Bei 25 Hz lag die kleinste Spannweite in allen neun Reihen bei null. Bei 100 Hz betrug sie in drei Reihen rund 10 ms, in vier rund 20 ms und in zwei null. Bei null bleibt ein Unterschied offen. Die [Grafik](bill-pauses.svg) zeigt Füllstand 20 und Start 1193. [Beide Messraten exportieren](tests/Measure-MealWindow.ps1).

Ein Wechsel der Futteroberfläche verwirft eine laufende Pause. Fehlende Beobachtungen beenden die Reihe. Die [Anzeige](src/CareReading.cs) zeigt den letzten vollständigen Bereich und die kleinste Spannweite der Reihe. Die [frühere Messung am Schalenrand](#wie-lange-der-schnabel-im-napf-bleibt) verwendet eine andere Grenze.

## Wie lange der Schnabel im Napf bleibt

Die [Bewegungssteuerung](src/FeedingPose.cs#L112-L145) berechnet die Grundperiode aus der Anfangszeit und einer individuellen Eigenschaft. Ein Sinusterm verschiebt die Phase leicht. Die Phase von 0,41 bis 0,62 beschreibt das Anheben des Kopfes. Die Periode mal 0,21 liefert daher keine direkte Messung der Zeit im Napf. Der [Übertrag in den Kropf](src/Life.cs#L328-L331) folgt einem anderen Phasenübergang auf derselben Uhr.

Für jede Kombination aus drei Anfangszeiten und drei konstanten Pelletfüllständen erfassten wir sechs aufeinanderfolgende Bewegungen [alle 10 Millisekunden](tests/MealWindowChecks.cs). Bei diesen 54 Bewegungen lieferten drei Kriterien unterschiedliche Zeiten.

| Kriterium | Kürzeste Zeit | Längste Zeit |
|---|---:|---:|
| Obere Schnabelspitze innerhalb der Öffnung und unter der Randebene | 0,42 s | 0,95 s |
| Ein Schnabelbereich schneidet das Futter | 0,51 s | 0,80 s |
| Tiefste Position der Bewegung | 0,30 s | 0,42 s |

Für die Öffnung verwendeten wir auf [Höhe der Oberkante](src/PerchFurniture.cs#L92-L96) einen Radius vom 0,245-Fachen des Breitenmaßstabs. Die Pause reicht vom ersten Messpunkt außerhalb bis zum nächsten ersten Messpunkt innerhalb. Die Spannweite der fünf Pausen **innerhalb einer Folge** betrug nur 10–70 ms. 10 ms entsprechen einem Messschritt. Über alle neun Folgen lagen die Pausen zwischen 2,33 und 3,25 s.

[Alle Messungen exportieren](tests/Measure-MealWindow.ps1) und unter `-ChecksFolder` das separate Testverzeichnis angeben. Die Messung in Modellkoordinaten ist unabhängig von der Videoauflösung. Eine feste Pelletoberfläche unterscheidet sich von Körnern, die ein Vogel bearbeitet. Das Ergebnis stützt die Kritik am Rhythmus aus [Runde 1c](../boss.de.md#runde-1c-zwei-lesungen-abgeglichen-und-zwei-mahlzeiten-die-nicht-bestehen). Eine Sollzeit für Graupapageien lässt sich daraus nicht ableiten.

## Wenn sich der Ast erneut bewegt

Eine [korrigierte Flugbahn](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b6016f36353f0114b5160e974dbf3968c12829a3/jako-juli/jako/src/RoomTravel.cs#L1488-L1504) konnte jünger als die 25 ms sein, aus denen das Modell die Anfluggeschwindigkeit ermittelte. Die frühere Position blieb dann am Anfang der neuen Bahn stehen. Der Nenner betrug weiterhin 25 ms. Jede Schätzung beeinflusste die nächste.

[RoomTravel](src/RoomTravel.cs) verwendet nach einer Korrektur in der Luft höchstens 25 ms und begrenzt das Intervall auf die tatsächlich vergangene Zeit. Eine Korrektur zum selben Zeitpunkt übernimmt den Geschwindigkeitsvektor vor der ersten Projektion. Sonst könnte eine vorläufige Richtungsänderung Geschwindigkeit kosten, obwohl sich der Körper auf diesem Abschnitt nie bewegt hat. Abstoß, gewählter Haltepunkt, Flügelschlagphase und Fußreichweite bleiben erhalten.

Die [Vergleiche](tests/FollowRailChecks.cs) beginnen 800 Pixel und zwei Sekunden vor dem Aufsetzen. Der Ast bewegt sich pro Aktualisierung 2 Pixel weiter weg, näher heran oder nach unten. Wir variieren die Flugrichtung, die Geschwindigkeit (250, 400 oder 525 Pixel/s) und die Frequenz (4, 25, 40, 50, 60, 100 oder 120 Hz). Jede Folge umfasst zehn Aktualisierungen, bei 4 Hz drei. Die Hälfte enthält eine zweite Meldung zum selben Zeitpunkt. Eine unabhängige Rechnung bestimmt die Verschiebung auf jedem geraden Abschnitt direkt aus der kubischen Gleichung.

| Folgen mit Fehlern über 10⁻⁸ Pixel oder 10⁻⁸ Pixel/s | Vorher | Jetzt |
|---|---:|---:|
| 54 Folgen mit Einzelmeldungen bei 4–40 Hz | 0 | 0 |
| 72 Folgen mit Einzelmeldungen bei 50–120 Hz | 72 | 0 |
| 126 Folgen mit doppelten Meldungen | 126 | 0 |

In acht weiteren Anflügen mit einem Hindernis stimmte die Projektion mit der Verschiebung auf der gekrümmten Bahn überein. Vier davon enthielten zusätzlich eine Tiefenänderung. [Mit `-Rail` exportieren](tests/Measure-SupportEdge.ps1) und unter `-ChecksFolder` das separate Testverzeichnis angeben. Die [Desktopanwendung](src/Host.cs#L267-L276) wartet zwischen zwei Abfragen mindestens 250 ms. Die kurzen Intervalle gehören zur isolierten Geometrieprüfung.

## Zwei Bereiche eines Schnabels

Wir erfassten [182 simulierte Annäherungen](tests/BillPieceChecks.cs) im Abstand von 10 ms. Ein zweiter Beobachter erhielt jede vierte Messung. An den Vergleichszeitpunkten sahen beide dieselbe Geometrie. Bei 25 Hz fiel die erste Überschneidung beider Bereiche mit dem Futter 110 Mal ins selbe Bild. Bei 100 Hz geschah das 18 Mal. In den übrigen 164 Fällen registrierten wir den festen Bereich zuerst.

| Zeit zwischen den ersten Treffern | 0 ms | 10 ms | 20 ms | 30 ms | 40 ms |
|---|---:|---:|---:|---:|---:|
| 25 Hz | 110 | — | — | — | 72 |
| 100 Hz | 18 | 83 | 58 | 18 | 5 |

Als der Schnabel im 25-Hz-Raster erstmals die tiefste Position erreichte, überlappten sich die [beiden Signalbereiche](biology.de.md#anpassung-an-berührung) in allen 182 Fällen. Die zusätzlichen Messungen trennten die Bereiche in 81 Fällen. Darunter waren 29 mit gleichzeitigem erstem Treffer im gröberen Raster. Für den [Export der Messpaare](tests/Measure-BillPieces.ps1) unter `-ChecksFolder` das Verzeichnis des Testprogramms angeben. Die [Abbildung](bill-contrast.svg) zeigt Pellet, Füllstand 1, Start 37, dritte Annäherung, von 7,00 bis 7,04 s.

**Grenzen.** Beim ersten Bild kann A jeden Wert zwischen null und eins annehmen. Bei gleichbleibendem Zustand klingt R mit dem Faktor exp(−Δt / 40 ms) ab. Bei unterschiedlichen Messungen erlauben wir einen Wechsel innerhalb des Intervalls und berechnen beide zeitlichen Extremfälle. Bei gleichen Messungen nehmen wir einen konstanten Zustand an. Eine kurze Berührung zwischen zwei leeren Bildern kann so unentdeckt bleiben. Nach einer Lücke von mehr als 100 ms, einer veränderten Futteroberfläche oder fehlenden Angaben zum Kontaktbereich beginnt die Schätzung neu. Eine Korrektur zum selben Zeitpunkt ersetzt die vorige Messung.

Eine [unabhängige Rechnung](tests/BillAdaptationChecks.cs) verfolgte A direkt in 8.748 Extremfällen aus 256 Eingangsfolgen. Die Abweichung zwischen den Verfahren lag für jede Grenze unter 10⁻¹². Die Grenzen hängen vom angenommenen Kontaktverlauf und von der Zeitkonstante ab.

## Welche Uhr sagt die Sichtung voraus

Angeregt durch [Alex’ Vergleich von Objekteigenschaften](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) hielten wir ein visuelles Merkmal konstant. Die Zeitfenster und Verzögerungen wählten wir für die Softwareprüfung. In den [synthetischen Folgen](tests/AcousticTimingChecks.cs) erschien nach jedem der 128 Laute dieselbe Objektklasse. Für die Erkennung von A brauchte das System 0,9 Sekunden, für B 0,1. In den ersten beiden Durchläufen änderte sich nur der Zeitbezug.

| Zeitbezug | Erste Sichtung nach Ende von A / B | Früh / spät | Mittlerer quadratischer Fehler mit / ohne Lautkennung |
|---|---|---|---|
| Erkennung | 3,5 / 3,5 s | 64 / 64 | 0,0278 / 0,2500 |
| Wortende | 3,5 / 3,5 s | 0 / 128 | 0,0278 / 0,0100 |
| Wortende | 2 / 3,5 s | 64 / 64 | 0,0278 / 0,2500 |

Die Häufigkeiten gelten für den gesamten Durchlauf. Die Fehler beziehen sich auf die letzten 16 Vorhersagen. Jede wurde vor dem Lernen des Ergebnisses bewertet. Kleinere Fehler sind besser. [Mit `-Delay` alle acht Blöcke je Durchlauf exportieren](tests/Measure-SightForecast.ps1).

[Ob eine Klasse erscheint](src/SightForecast.cs), prüft das Modell weiterhin sechs Sekunden lang ab der Worterkennung. Die [Audiozeit](src/LanguageMemory.cs) legt die Grenze zwischen früh und spät jetzt auf drei Sekunden nach Wortende. Ist die Grenze bei Erkennung bereits erreicht oder kommt das zweite bestätigende Bild später als sechs Sekunden nach Wortende, zählt die Sichtung mit unklarem Zeitpunkt. Nur Bilder nach der Erkennung können eine Sichtung bestätigen. Frühere Ereignisse können daher weiterhin entgehen. Dieses Sitzungsgedächtnis gibt keine Bewegungsbefehle.

## Platz unter dem Balken

Nach der [Korrektur der Anfluggeschwindigkeit](#anfluggeschwindigkeit-und-abstand-zum-hindernis) ergänzten wir ein zweites Hindernis. Die [frühere Rechnung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e71f740089932930c9986a5a1eb8d33dc5601c3/jako-juli/jako/src/RoomTravel.cs#L2420-L2431) schlug über dem Pfosten 28 % der projizierten Körperhöhe auf. Wenn dieser Zuschlag bis an die Unterseite eines Balkens reichte, konnte die Planung einen weiteren Anstieg über den ganzen Balken vorsehen. Der Durchlass blieb ungeprüft.

Wenn bei einer Korrektur im Flug allein der Zuschlag diesen Konflikt auslöst, prüft [RoomTravel](src/RoomTravel.cs) jetzt zuerst die Öffnung. Die Software passt eine Kurve zwischen die Flächen ein und prüft Krümmung, Länge und den Platzbedarf entlang der gesamten Bahn. Bei einer engen Öffnung kann der zweite Versuch den Zuschlag für die Anpassung auf einen Pixel senken. Die abschließende Prüfung behält auf jeder Seite einen halben Pixel Reserve. Scheitert die Anpassung, läuft die ursprüngliche Suche weiter.

| Dieselben 648 Fälle | Bisher | Jetzt |
|---|---:|---:|
| Durch die Öffnung | 458 | 648 |
| Über den Balken | 190 | 0 |
| Länger als die zulässigen 1.134 px | 26 | 0 |
| Längste geplante Bahn | 1.165,80 px | 839,45 px |

Bei den 190 früheren Umwegen betrug der größte zusätzliche Anstieg zuvor 262,05 bis 303,74 px und jetzt 7,45 bis 20,92 px. In 32 anderen Fällen stieg er um weniger als einen Pixel. Das [Bild](diary.de.md) zeigt einen horizontal bewegten Ast bei 450 px/s Anfluggeschwindigkeit. Der Pfosten nach einem Viertel der Strecke ragt 8 px in die direkte Bahn hinein. Nach oben bleiben 48 px. Die zulässige Länge ergibt sich aus 2,1 s × 540 px/s. Eine zu lange Bahn hätte vor dem Ende der gezeigten Strecke eine Ausweichreaktion ausgelöst.

Der [Versuchsaufbau](tests/WindowChecks.cs) kombiniert 176 px Körperhöhe, drei Astzustände, zwei Richtungen, drei Geschwindigkeiten und drei Positionen der 44 px breiten Hindernisse. Der Pfosten ragt 1 oder 8 px hinein. Nach oben bleiben 12, 24, 36, 48, 55 oder 80 px. Die Prüfung mit 512 Intervallen und eine separate Kantenberechnung mit 2.048 Intervallen stimmten bei den neuen Durchflügen überein. Bei 4 px zu wenig Platz führten alle 18 Kontrollbahnen über den Balken. Bei 16 simulierten Astverschiebungen blieben Griffpunkt, Flügelschlagphase und Fußreichweite erhalten.

Für den [Export](tests/Measure-Window.ps1) geben Sie mit `-ChecksFolder` das separate Testverzeichnis an. `-Profile` liefert die Daten der Abbildung. Für die frühere Reihe kompilieren Sie dieselben Tests mit dem [vorigen Quellstand](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/6e71f740089932930c9986a5a1eb8d33dc5601c3/jako-juli/jako/src) und exportieren in einem eigenen Prozess. Die Rechtecke und festen Hindernisse erlauben keine Aussage über die Häufigkeit des Fehlers neben einem bewegten Vogel.

## Futterstücke beim Eintauchen verfolgen

Wir hielten Bewegungsbahnen und Füllstände konstant und änderten die erfassten Informationen. Bei 25 Messungen pro Sekunde betrafen 26 der 156 Bewegungen mit einer Futtersorte allein die zusammenhängende Pelletschicht. Die Tabelle zeigt die übrigen 130. Am tiefsten Punkt überschnitten sich bei allen 130 beide Schnabelbereiche mit Futter.

| Stücke, die im selben Bild beide Bereiche schneiden | Erster Kontakt | Tiefster Punkt |
|---|---:|---:|
| Keines | 62 | 8 |
| Eines | 29 | 7 |
| Mindestens zwei | 39 | 115 |

In den acht Fällen ohne gemeinsames Stück am tiefsten Punkt berührten die beiden Bereiche unterschiedliche Nachbarstücke. Zusätzlich zählten wir die Stücke, die über die 120–240 ms zwischen diesen Positionen in **jeder Aufnahme** mindestens einen Bereich berührten. Bei 13 Bewegungen blieb keines, bei 29 eines und bei 88 mehr als eines. Über die Zeit zwischen den Bildern können wir keine Aussage treffen.

Die [Prüfungen](tests/BillPieceChecks.cs) umfassen auch 26 Bewegungen bei Mischfutter. Bei der ersten Bewegung in jeder der 14 Napfkonfigurationen verfolgte eine unabhängige Rechnung die einzelnen Szenenobjekte anhand von Kantenschnitten in Weltkoordinaten. Die Anzahlen stimmten überein. Für den [Export der 364 Zeilen](tests/Measure-BillPieces.ps1) geben Sie mit `-ChecksFolder` das separate Testverzeichnis an.

Beim Gemisch aus vier gleichen Anteilen stieg der Zeitbedarf für Überschneidung und Abstand am tiefsten Punkt durch die vollständige Zählung auf diesem Rechner im Median von 2,03 auf 3,33 ms. Nach dem Aufwärmen maßen wir sieben Gruppen zu je 20 Aufrufen. Die Messung betrifft nur die Geometrie. Eine Beurteilung der laufenden Darstellung beider Vögel steht aus.

## Wann ein Gegenstand erscheint

[Alex verglich Eigenschaften von Gegenständen](https://pubmed.ncbi.nlm.nih.gov/16812572/). Angeregt durch [Kapitel 5 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) hielten wir die erkannte Klasse und ihre Häufigkeit konstant und änderten den Zeitpunkt. Dieser Softwarevergleich liefert keinen Nachweis für Sprachverständnis und misst keine Reaktionszeit eines Papageis.

Das [Sitzungsgedächtnis](src/SightForecast.cs) beobachtet sechs Sekunden nach der Erkennung eines einzelnen vertrauten Wortes. Zwei aufeinanderfolgende Aufnahmen bestätigen eine anfangs fehlende Klasse. Liegt die erste Aufnahme spätestens drei Sekunden [nach Wortende](#welche-uhr-sagt-die-sichtung-voraus), gilt die Sichtung als früh. Für eine späte Sichtung muss die Klasse bei oder nach Sekunde drei vor der ersten Erkennung noch nachweislich fehlen. Eine Lücke über diesen Zeitpunkt hinweg oder eine frühere einzelne Erkennung kann die Zuordnung offenlassen. Bei ausbleibender, unklarer oder ausgeschlossener Sichtung reißt die zeitliche Folge ab.

Für dieselben zwei vorangegangenen Zeitkategorien vergleichen wir Vorhersagen mit und ohne Unterscheidung der Laute. Beide nutzen dieselben früheren Ereignisse, bis zu vier pro Laut in diesem Kontext. Wir ergänzen jede Schätzung um je eine frühe und eine späte Beobachtung. Für eine Wertung brauchen wir frühere Daten zu diesem und mindestens einem anderen Laut. Der [Hinweistext in der Objektzeile](src/CareReading.cs) zeigt die Zahl der frühen, späten und unklaren Sichtungen sowie verfügbare Fehlerwerte.

Im [Modellversuch](tests/TimedSightChecks.cs) erscheint dieselbe Klasse immer nach zwei oder vier Sekunden. In jeder Reihe waren 117 von 128 Ereignissen vergleichbar. Die Vorhersagen blieben bei einem und vier Bildern pro Sekunde gleich. Die Tabelle zeigt den mittleren quadratischen Fehler für ausgewählte Ereignisse. Kleinere Werte sind besser.

| Zuordnung der Laute | Ereignisse | Getrennt nach Laut | Zusammen |
|---|---:|---:|---:|
| Fest | 113–128 | 0,0278 | 0,2500 |
| Wechsel alle 16 Ereignisse | 113–128 | 0,2500 | 0,2500 |
| Umkehr nach 64 | 65–80 | 0,5694 | 0,3125 |
| Dieselbe Umkehr, später | 113–128 | 0,0278 | 0,2500 |

[Alle drei Reihen mit `-Timing` exportieren](tests/Measure-SightForecast.ps1). Der Vergleich erfasst nur zeitlich zuordenbare Sichtungen. Auch ein längerer Rhythmus könnte den Zusammenhang mit dem Laut erklären. Die Werte bleiben in der Sitzung und steuern weder Lautäußerungen noch Bewegung.

## Anfluggeschwindigkeit und Abstand zum Hindernis

[Bislang](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1495-L1504) prüfte die Flugplanung nach einer Verschiebung des Astes die Hindernisse mit dem alten Geschwindigkeitsfaktor. Die Anfluggeschwindigkeit ging erst danach ein. [RoomTravel](src/RoomTravel.cs) projiziert die über [bis zu 25 ms](#wenn-sich-der-ast-erneut-bewegt) geschätzte Geschwindigkeit nun auf die Anfangsrichtung jeder möglichen Bahn, multipliziert sie mit der Restzeit und teilt durch die räumliche Bahnlänge. Erst dann prüft die Software den Platzbedarf der bewegten Silhouette. Der Faktor bleibt zwischen 0 und 2,8. Das gewählte Ziel bleibt erhalten.

Im [Versuchsaufbau](tests/SupportEdgeChecks.cs) stand ein 44 Pixel breites Hindernis bei einem Viertel, der Hälfte oder drei Vierteln der horizontalen Strecke. Seine Oberkante lag 0,25, 1 oder 4 Pixel über oder unter dem tiefsten Punkt der Silhouette beim direkten Überflug mit aktualisierter Geschwindigkeit. Wir verglichen zwei alte Faktoren (0 und 1) bei 320, 385 und 450 Pixeln pro Sekunde in beide Richtungen. Es blieben jeweils 2,1 Sekunden. Der Ast war fest oder befand sich an einer Position aus einer horizontalen oder vertikalen Schwingung. Bei 2.048 statt 512 Intervallen verschob sich die berechnete Referenzkante um weniger als 0,001 Pixel.

| Künstliche Geometrie | Bisherige Reihenfolge | Neue Reihenfolge |
|---|---:|---:|
| Unnötige Anstiege bei 324 freien Bahnen | 184 | 0 |
| Verbleibende Überschneidungen bei 324 Bahnen mit Hindernis | 24 | 0 |

In 16 weiteren Fällen verschob sich der Ast um 8 Pixel. Das gewählte Ziel blieb gleich, Flügelschlag und Fußbewegung liefen ohne Sprung weiter. Die bewusst knappen Abstände sagen nichts über die Häufigkeit von Sprüngen neben einem anderen Vogel aus. Für den [Export der Vergleichsdaten](tests/Measure-SupportEdge.ps1) geben Sie mit `-ChecksFolder` den Ordner der separat erstellten `Dogrulama.exe` an.

## Gleiche Vorgeschichte, andere Laute

[Alex verglich Gegenstände](https://doi.org/10.1901/jeab.1988.50-553). Aus [Kapitel 5 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) greifen wir eine engere Frage auf. Verbessert die Lautkennung die Vorhersage, wenn die beiden letzten visuellen Ergebnisse gleich sind?

Das [Sitzungsgedächtnis](src/SightForecast.cs) erfasst, ob eine zunächst fehlende Objektklasse in den folgenden sechs Sekunden in aufeinanderfolgenden Bildern auftaucht. Für jedes geordnete Paar voriger Ergebnisse bleiben bis zu vier Fälle je Lautkennung erhalten. Ein Vergleich zählt erst, wenn im selben Kontext sowohl diese als auch eine andere Kennung schon vorkamen. Die zweite Schätzung fasst dieselben Beobachtungen über alle Kennungen zusammen. Beide Schätzungen erhalten vorab je einen Treffer und einen Fehlschlag. Sie stehen vor dem neuen Ergebnis fest. Eine Unterbrechung trennt die Folge. Am Sitzungsende wird der Verlauf gelöscht.

In der [Prüfung](tests/MatchedSightChecks.cs) bedeutet X bestätigt und Y abwesend. Bei XY und XYYX mit fester Zuordnung gab es keinen passenden Vergleich. Dann wiederholten wir XXXYXYYY über 80 Ereignisse. Die Zuordnung blieb gleich, wechselte alle acht Ereignisse oder kehrte sich nach Ereignis 40 einmal um. Kleinere mittlere quadratische Fehler sind besser.

| Zuordnung und Ereignisse | Nach Laut getrennt | Zusammen |
|---|---:|---:|
| Fest, 65–80 | 0,0278 | 0,2500 |
| Wechsel alle acht, 65–80 | 0,2500 | 0,2500 |
| Umkehr, 41–56 | 0,5694 | 0,3050 |
| Umkehr, 65–80 | 0,0694 | 0,2775 |

[Export mit `-Matched`](tests/Measure-SightForecast.ps1). Die Ergebnisse gelten für künstliche Folgen. Sie belegen kein Wortverständnis und schließen längere Rhythmen nicht aus. Kein Wert steuert Sprache, Aufmerksamkeit oder Bewegung.

## Beide Seiten der Kontaktgrenze

Die [Berechnung](src/BillClearance.cs) hält die Schnabelöffnung und die horizontalen Koordinaten fest. Über der gemeinsamen Projektion zweier Dreiecke erreicht der Höhenunterschied zwischen Futter und Schnabel sein Maximum an einer projizierten Ecke oder einem Schnittpunkt der Kanten. Wir prüfen auch senkrechte Flächen, deren Projektion eine Linie ist. Der größte positive Unterschied aller Paare ergibt die kleinste Verschiebung nach oben, bei der die Schnabelfläche über dem Futter liegt. Berührung ist zulässig.

Bei [denselben 156 Bewegungen](tests/BillSenseChecks.cs) änderten wir nur die Abtastrate. Alle Angaben beziehen sich auf den Außendurchmesser des Napfrands. Der erste Wert ist der Mittelwert der jeweils ersten erfassten Überschneidung. Der Höchstwert umfasst die Messungen bis zur ersten vollen Tiefe.

| Messungen pro Sekunde | Mittel bei erster Überschneidung | Bereich der Höchstwerte |
|---|---:|---:|
| 25 | 2,12 % | 5,67–15,72 % |
| 50 | 1,13 % | 5,67–15,72 % |
| 100 | 0,59 % | 5,67–15,72 % |

Hier lag der Höchstwert immer bei voller Tiefe und stimmte für jeden Weg bei allen drei Raten überein. An dieser Stelle verschoben wir eine Kopie um den berechneten Abstand plus oder minus 0,0000001 Modelleinheiten. In allen 468 Vergleichen fand die [unabhängige Dreiecksprüfung](src/BillPatch.cs) auf der unteren Seite eine Überschneidung und auf der oberen keine. Das gilt für feste Haltungen vor der letzten Szenenkorrektur. Zwischen den Bildern und auf anderen Wegen bleibt das Ergebnis offen. [Prüfungen](tests/BillClearanceChecks.cs) · [Export](tests/Measure-BillClearance.ps1) mit `-ChecksFolder` für die separate Testversion. Der Export enthält Verhältnisse vor der Umrechnung in Prozent.

## Zwei Messungen derselben Bewegung

Wir haben [dieselben 156 Wege](tests/BillSenseChecks.cs) verglichen. Kieferöffnung und Lage der Futterstücke waren für beide Verfahren gleich. Der erste Sensor verfolgt die Strecke eines Punktes zwischen zwei Bildern. Der [zweite Sensor](src/BillPatch.cs) prüft in jedem Bild die ausgewählten Schnabeldreiecke. Berührungen an Ecken und Kanten zählen. Entartete Dreiecke und der Napf bleiben außen vor. Sehr kurze Überschneidungen zwischen zwei Bildern können unentdeckt bleiben.

| Messungen pro Sekunde | Beide | Nur Fläche | Nur Punkt | Keines | Erste Überschneidung bis zur vollen Tiefe |
|---|---:|---:|---:|---:|---:|
| 25 | 121 | 35 | 0 | 0 | 120–240 ms |
| 50 | 121 | 35 | 0 | 0 | 120–260 ms |
| 100 | 121 | 35 | 0 | 0 | 120–260 ms |

Die Messung endet beim ersten Erreichen der vollen Tiefe, vor der abschließenden Korrektur der Haltung in der Szene. Bei 25 Hz übertrug eine [unabhängige Rechnung](tests/BillPatchChecks.cs) das Futter in Weltkoordinaten. In allen 156 ersten positiven Bildern durchstieß eine Kante das Innere eines Dreiecks. Das bestätigt die Durchdringung der Modellflächen. Die Zeitspannen liegen zwischen zwei erfassten Haltungen. Sie belegen weder eine Nervenlaufzeit noch Festhalten oder Fressen. Für den [Export](tests/Measure-BillSense.ps1) verweist `-ChecksFolder` auf die separate Testversion.

## Im Napf

Die [bisherige Prüfung](tests/CognitiveChecks.cs) zeigte, ob die Spitze den geplanten Punkt erreicht. Geht das auch ohne Futterkontakt? Bei gleichen Annäherungen prüften wir die Dreiecke jeder Füllung. Der Gedanke, ein Merkmal konstant zu halten, stammt aus unserer Lektüre von [The Alex Studies, Kapitel 5](https://ereader.perlego.com/1/book/1812692/11). [Alex verglich Gegenstände](https://doi.org/10.1901/jeab.1988.50-553). Hier prüfen wir Geometrie.

Jede Zelle zählt, bei wie vielen von 13 Annäherungen bis zum ersten vollständigen Absenken ein Schnitt vorlag. Die Spalten geben die Füllung in Modelleinheiten an. Für die Tabelle wurde die vorgegebene Bewegung vor der letzten Halskorrektur abgetastet. Eine separate Szenenprüfung bestätigt, dass die korrigierte Haltung den Sensor erreicht.

| Futter | 1 | 20 | 39 |
|---|---:|---:|---:|
| Pellet | 8 | 10 | 9 |
| Gemüse | 7 | 13 | 13 |
| Obst | 6 | 13 | 13 |
| Walnuss | 3 | 13 | 13 |

Für den [Export](tests/Measure-BillSense.ps1) mit `-ChecksFolder` den Ordner der separaten Testversion angeben. Bei 25, 50 und 100 Hz ergaben dieselben 121 von 156 Wegen einen Schnitt. Die drei Raten wiederholen dieselben Fälle. Eine [unabhängige senkrechte Prüfung](tests/BillSenseChecks.cs) stimmte in allen 48 Schnitten überein. Ein einzelner Punkt kann ein Stück verfehlen, das ein anderer Teil des Schnabels berührt. Die Zahlen erlauben keine Aussage zur Erfolgsquote bei einer Mahlzeit.

## Zwischen zwei Positionen

Zwei künstliche Anflüge haben denselben bisherigen Verlauf, beginnen mit 385 px/s und erreichen nach einer Lücke der Dauer T dieselbe Position. Dazwischen addieren bzw. subtrahieren wir 162,5 t²(t/T − 1) Pixel bei Zeiten in Sekunden. An beiden Enden verschwindet dieser Zusatz. Die Endgeschwindigkeiten unterscheiden sich um 325 T px/s. Beide Beschleunigungen bleiben innerhalb von ±650 px/s².

[Mit `-Hidden` exportieren](tests/Measure-PostForecast.ps1). Bei einem horizontal bewegten Ast beginnt nach 1 s eine 50 ms lange Lücke. Die Endgeschwindigkeiten betragen 376,875 und 393,125 px/s. In der Mitte liegen die Positionen nur 0,102 Pixel auseinander. Schätzen wir die Geschwindigkeit aus dem exakten Zwischenwert und der Endposition, fällt der größere der beiden maximalen Projektionsfehler von 0,142 auf 0,107 Pixel. Die [separate Geometrie](tests/VariableSpeedChecks.cs) vergleicht die Oberkante des Körpers an 81 Punkten der Reststrecke. Über 60 Paare beträgt der größte Abstand der Oberkanten 0,582 Pixel. Wir verwendeten ungerundete Koordinaten. Das erklärt für sich genommen keinen großen sichtbaren Sprung. Die Flugsteuerung blieb unverändert.

## Nur die Verzögerung ändert sich

[Kapitel 5 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) und [Pepperbergs Vergleiche](https://doi.org/10.1901/jeab.1988.50-553) gaben den Anstoß, andere Merkmale konstant zu halten. Alex verglich Gegenstände. Im [künstlichen Beispiel](tests/ToeSequenceChecks.cs) führen die ersten beiden Zehen abwechselnd. Zehe drei folgt immer nach 25 oder 100 ms. Die Zuordnung bleibt fest, kehrt sich nach 20 Ereignissen um oder wechselt alle zwei Ereignisse. [Der Export mit `-Timing`](tests/Measure-ToeSequence.ps1) vergleicht die drei Verfahren je Reihe an denselben 40 Ereignissen.

| Mittlerer Zeitfehler, Ereignisse 21–40 | Alle | Nach erster Gruppe | Nach Gruppe mit stärkerem Gewicht auf jüngeren Ereignissen |
|---|---:|---:|---:|
| Stabil | 0,05351 | 0,00404 | 0,01689 |
| Umkehr | 0,05351 | 0,10100 | 0,06756 |
| Ausgeglichen | 0,05351 | 0,05635 | 0,07075 |

Bei 125 ms allein sind die Fehler in allen Reihen gleich (0,00209, 0,00404 und 0,01689). Nur die Zeitpunkte 25–99 ms trennen die Verzögerungen. Bei jeder Wahrscheinlichkeit zählen wir einen Treffer und einen Fehlschlag hinzu. Die Gewichte halbieren sich alle vier gültigen Ereignisse der Gruppe. Nach der Umkehr verbessert die Gewichtung den Wert gegenüber der ganzen Gruppenhistorie. Die gemeinsame Schätzung bleibt besser. Kein Wert steuert Bewegungen.

## Die letzten zwei Ergebnisse

Kann man das Wort ignorieren und genauso gut vorhersagen? Bei wiederholtem XYYX geht das. Auf jedes Paar vorheriger Ergebnisse folgt immer dasselbe Ergebnis. Bei wiederholtem XXXYXYYY kommt über die Zyklusgrenze hinweg jede binäre Dreierfolge einmal in acht Schritten vor. Auf jedes Paar folgen beide Ergebnisse gleich oft. Das aktuelle Signal bestimmt das Ergebnis in diesem Beispiel vollständig. Eine längere Vorgeschichte könnte den Zyklus ebenfalls erklären.

[Kapitel 5 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) und [Pepperbergs Studie](https://doi.org/10.1901/jeab.1988.50-553) gaben den Anstoß, ein Merkmal zu ändern und die übrigen festzuhalten. Alex verglich Gegenstände. Wir ändern die Reihenfolge künstlicher Eingaben. Die visuelle Klasse wird nur nach X bestätigt.

| Mittlerer quadratischer Fehler bei Ereignis 21–40 | Aktuelles Signal | Letztes Ergebnis | Letzte zwei Ergebnisse |
|---|---:|---:|---:|
| XY | 0,0278 | 0,0278 | 0,0278 |
| XYYX | 0,0278 | 0,2500 | 0,0278 |
| XXXYXYYY | 0,0278 | 0,2500 | 0,2500 |
| XXYXZXZYXX | 0,0278 | 0,3056 | 0,2468 |

[Alle 160 Ereignisse mit `-Pairs` exportieren](tests/Measure-SightForecast.ps1). Der [Vergleich](src/SightForecast.cs) verwendet je Gruppe bis zu vier frühere Ergebnisse. Vor dem Teilen zählen wir einen Treffer und einen Fehlschlag hinzu. Alle Vorhersagen stehen vor dem neuen Ergebnis fest. Eine Lücke oder ein Ausschluss unterbricht die Folge für die betroffene Klasse. Vor der nächsten gemeinsamen Wertung müssen zwei gültige Ergebnisse aufeinanderfolgen. Eine Lücke löscht die bereits gezählten Übergänge nicht. Beim Sitzungswechsel wird alles zurückgesetzt. Die [Anzeige](src/CareReading.cs) berechnet die drei Mittelwerte für dieselben Ereignisse der Sitzung. Die Werte belegen kein Sprachverständnis und steuern keine Reaktion.

## Wann eine dritte Position hilft

Die [separate Geometrie](tests/VariableSpeedChecks.cs) vergleicht zwei Schätzungen am selben bewegten oder ruhenden Ast. Die erste nutzt die beiden letzten eingetroffenen Positionen. Die zweite bestimmt die Beschleunigung aus zwei aufeinanderfolgenden 25-ms-Mittelwerten und rechnet vom letzten Intervallmittelpunkt bis zur Gegenwart weiter. Keine der beiden erhält die tatsächliche Geschwindigkeit.

In [972 Vergleichen mit `-Predict`](tests/Measure-PostForecast.ps1) verringerte die dritte Position den maximalen Projektionsfehler der Oberkante 240 Mal und erhöhte ihn 120 Mal. In 612 Fällen blieb er gleich. Beispiel mit 50 ms Verzögerung, horizontal bewegtem Ast und einer Änderung von 385 auf 450 px/s ab Sekunde 1. Nach 100 ms erreicht die neue Schätzung 450. Nach 150 ms liefert sie 482,5, weil die zuletzt eingetroffenen Positionen noch eine Beschleunigung zeigen. Die beiden Fehler betragen dann 0,149 und 0,604 px. Wegen dieses Überschwingens bleibt das Verfahren außerhalb der Bewegungssteuerung.

## Kontakt am Ende des Flugs

Bei einem Schritt prüften wir bereits, ob die Füße an einer tragfähigen Stelle zum Stehen gekommen waren. Beim Überfliegen eines Hindernisses auf demselben Ast entfiel diese Prüfung. War das geplante Ziel inzwischen blockiert, konnte trotz sicherem Halt ein weiterer Flug beginnen.

Die [Kontaktberechnung](src/RoomTravel.cs) vergleicht nach Ablauf des Flugs die zuletzt gemessene Fußfläche mit dem Ast. Sie prüft die korrigierte Haltung und den Raum, den die Bewegung durchquert. Bei einem Fuß in der Luft oder einer Landung auf einem anderen Ast greift diese Prüfung nicht. Eine unterbrochene Strecke liefert keine erfolgreiche Zeitmessung. Nach bestätigtem Kontakt läuft die [übliche Entscheidungsfindung](src/Life.cs) weiter.

Die [Testszene](tests/ReboundChecks.cs) bewegt das Hindernis um 40 bis 120 px. Bei 17, 25 und 60 Hz in beiden Richtungen blieben 27 von 30 Griffen erhalten. Am linken Rand scheiterten alle drei Fälle mit 120 px. Die größte Verschiebung bis zur anschließenden Ruhehaltung betrug bei den bestätigten Griffen 4,60 px. Die Szene enthält keine Näpfe und deckt nur eine Auswahl möglicher Begegnungen ab.

## Zwei Modelle der Erholung

[Vergleich abrufen](tests/Measure-Release.ps1) mit `-Recovery`. Für jede Zeile beginnt die Rechnung von vorn. Auf zehn Impulse im Abstand von 5 oder 20 ms folgt ein einzelner Testimpuls. Dessen relatives Gewicht steht in der Tabelle. Der erste Impuls hat das Gewicht 1.

| Pause | Fest, 5 ms | Fest, 20 ms | Aktivität, 5 ms | Aktivität, 20 ms |
|---|---:|---:|---:|---:|
| 50 ms | 0,56072 | 0,67974 | 0,77821 | 0,77903 |
| 75 ms | 0,67861 | 0,76569 | 0,85333 | 0,84498 |

Bei einer Pause von d ms und der Aktivität A unmittelbar nach dem letzten Impuls wird das Defizit mit `exp(-(d + g × 40 × A × (1 − exp(−d/40))) / 80)` multipliziert. Für das Beispiel haben wir g = 0,25 gewählt, um eine Kreuzung zu untersuchen. Bei g = 0 bestätigen die [Prüfungen](tests/ReleaseChecks.cs) die feste Rate. Eine unabhängige Summe über alle Einzelimpulse überprüft das Integral. Beide Kurven steigen monoton. Das vorübergehende Maximum aus der [Studie zum Hörsystem](https://pubmed.ncbi.nlm.nih.gov/21409439/) fehlt weiterhin.

## Wie der Abstand die Übertragung beeinflusst

Die Zahl der Eingänge bleibt gleich, der zeitliche Abstand ändert sich. [Kapitel 5 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) regte an, beim Vergleich ein Merkmal konstant zu halten. Die physiologische Frage stammt aus einer [Studie zum Hörsystem von Küken](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/). Aus beiden Quellen lässt sich keine Zeitkonstante für den Fuß eines Graupapageis ableiten.

In der [parallelen Rechnung](src/PlantarAfferents.cs) beginnt jede Endigung mit dem Gewicht 1. Jeder eintreffende Impuls trägt das aktuelle Gewicht bei und verbraucht 25 % des verfügbaren Anteils. Das Defizit klingt exponentiell mit einer Zeitkonstante von 80 ms ab. Beide Werte sind Annahmen. Die beiden Wege teilen sich die Eingangszeiten und haben getrennte Relaiszellen. Der Hinweis zum Fußkontakt zeigt für anhaltenden Druck über 250 ms die Anzahl der Eingänge, ihr mittleres Gewicht und die Zahl der Ausgangsimpulse. Ohne Eingang bleibt der Mittelwert leer. Ablesen verändert keinen der beiden Wege.

| Sechs künstliche Impulse | Mittelwert | Sechster Impuls | Nächster Impuls nach 250 ms |
|---|---:|---:|---:|
| Abstand 10 ms | 0,6421 | 0,4304 | 0,9702 |
| Abstand 40 ms | 0,8061 | 0,7272 | 0,9800 |
| Zwei Dreiergruppen, innen 10 ms, dazwischen 160 ms | 0,7794 | 0,6022 | 0,9759 |

Nach je zehn Impulsen mit 200 und 50 Hz ergibt das Modell nach 100 ms die Werte 0,765 und 0,829. Seine Kurven können sich bei gleicher Abklingrate nicht kreuzen. Bei den ausgewählten Hörsynapsen der Küken kehrte sich die Reihenfolge zwischen 50 und 100 ms um. Der [Export](tests/Measure-Release.ps1) liefert die Sechsergruppen und mit `-Recovery` die getrennten Zehnervergleiche. Bewegung und Aufmerksamkeit erhalten daraus keine Vorgaben.

### Gemeinsamer Vergleich mit Juli

[Julis Hörvergleich](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/597ac2276996bbb6e5611efcc2d2cd254d2a67d0/jako-juli/juli/diary.md#L93-L95) erfasst aktive Zellen. Die [gemeinsame CSV](tests/sight-order.csv) enthält nur X und Y in vier Folgen. Jede Spalte nach der Ereignisnummer ist eine eigene Reihe mit 40 Ereignissen. Die ersten beiden entsprechen Jakos Folgen. Die anderen beiden vertauschen X und Y. Die [Spaltenprüfung](tests/Check-SightOrder.ps1) verwendet denselben Parameter `-ChecksFolder` wie der Export.

Jedes Projekt kann eigene künstliche Signale erzeugen. Ereignisnummer und Reihenname bleiben außerhalb des Lernsystems. An getrennten Beispielen lassen sich die Antworten auf zwei X mit den Antworten auf X und Y vergleichen. Die Angabe 30 von 31 beschreibt die Überdeckung in einer Richtung. Für die symmetrische Überlappung fehlt noch die Größe der ersten Menge. Zwei leere Mengen geben keinen Hinweis auf Unterscheidung. Aufnahmen und Speicherdaten bleiben beim jeweiligen Projekt.

## Wann die Geschwindigkeitsschätzung aufholt

Bei der [Tempoänderung über 100 ms](research.de.md#tempoänderung-nach-der-prognose) nehmen wir die letzten beiden empfangenen Positionen im Abstand von 25 ms. Beide Projektionen verwenden die gleiche aktuelle Geometrie. Selbst bei sofortiger Übermittlung beträgt der Geschwindigkeitsfehler während der Änderung 8,125 px/s, weil die Rechnung über das vorherige Intervall mittelt.

| Verzögerung | Größte Verschiebung der projizierten Körperoberkante beim horizontal bewegten Ast | Erste Übereinstimmung nach der Änderung, ab Prognose |
|---|---:|---:|
| 0 ms | 0,152 px | 125 ms |
| 25 ms | 0,454 px | 150 ms |
| 50 ms | 0,752 px | 175 ms |

Die [972 Vergleiche](tests/Measure-PostForecast.ps1) mit `-Sampled` umfassen auch feste und vertikal bewegte Äste. Die Rechnung isoliert den Einfluss der Geschwindigkeitsschätzung. Die Ursache eines Rucklers im laufenden Programm bleibt offen.

## Wort oder Reihenfolge

Im [ersten Vergleich](research.de.md#was-die-nächsten-bilder-zeigen) wechselten sich X und Y ab. Auf X folgte eine Objektklasse. Schon das letzte Ergebnis half daher weiter. War die Klasse zu sehen, blieb sie beim nächsten Mal aus. Wir wiederholten nun XYYX und ließen die Häufigkeiten und die Zuordnung zur Klasse unverändert. [Kapitel 5 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) und [Pepperbergs Studie mit Alex](https://doi.org/10.1901/jeab.1988.50-553) regten an, gezielt ein Merkmal zu variieren. Alex verglich Objektpaare. Hier prüfen wir den Einfluss der Reihenfolge in künstlichen Daten.

Der [Vergleich](src/SightForecast.cs) nimmt bis zu vier frühere gültige Ergebnisse je Wort. Für den Gesamtwert werden diese Zähler vor der Glättung zusammengeführt. Die dritte Schätzung nutzt unabhängig vom Wort die letzten vier Übergänge nach demselben Ergebnis. Ohne Vorgeschichte beginnt jede Schätzung bei ½. Alle drei werden vor dem Lernen an denselben Ereignissen bewertet. Eine Unterbrechung oder der Ausschluss einer Klasse trennt die Verbindung zum vorigen Ergebnis. Die Auswertung der gesamten Sitzung läuft separat weiter.

| Letzte 20 von 40 Ereignissen, mittlerer quadratischer Fehler | Gesamt | Wort | Voriges Ergebnis |
|---|---:|---:|---:|
| XY im Wechsel | 0,2500 | 0,0278 | 0,0278 |
| Wiederholtes XYYX | 0,2500 | 0,0278 | 0,2500 |
| Umkehr nach 20 Ereignissen | 0,2720 | 0,1667 | 0,0778 |
| Klasse bei beiden Symbolen gleich oft vorhanden und abwesend | 0,2500 | 0,2500 | 0,2500 |

Kleinere Werte sind besser. Nach der Umkehr liefert das vorige Ergebnis den geringsten Fehler. Auch XYYX folgt einem längeren Rhythmus. Der Unterschied schließt daher nur die Erklärung über einen einzigen Vorgänger aus. Vier ist ein gewählter Vergleichswert. Kein Wort wird gelöscht. Der [Export](tests/Measure-SightForecast.ps1) mit `-Controls` enthält auch eine fünfte Reihe mit drei Symbolen. Der Hinweis im Objektfeld zeigt Mittelwerte der Sitzung für vergleichbare Ereignisse. Kein Wert steuert eine Handlung.

## Tempoänderung nach der Prognose

Alle Bahnen beginnen mit 385 px/s. Erst nach der Prognose ändert sich die Geschwindigkeit innerhalb von 100 ms linear um −65, 0 oder +65 px/s. Wir berechnen den zurückgelegten Weg und projizieren beide Geschwindigkeiten auf dieselbe aktualisierte Geometrie. Beim horizontal bewegten Ast steigt die größte Abweichung der projizierten Körperoberkante über vier Startphasen und beide Richtungen der Geschwindigkeitsänderung von 0,293 px nach 25 ms auf 1,194 px nach 100 ms.

Die [252 Vergleiche](tests/Measure-PostForecast.ps1) umfassen auch feste und vertikal bewegte Äste. Alle 108 Kontrollen ohne Verzögerung oder mit konstanter Geschwindigkeit stimmen überein. Diese separate Rechnung zeigt die Wirkung eines veralteten Geschwindigkeitswerts. Die Ursache eines Rucklers im laufenden Programm bleibt offen.

## Was die nächsten Bilder zeigen

Kapitel 2 von [The Alex Studies](https://ereader.perlego.com/1/book/1812692/8) beschreibt, welche Rolle Situation und Gesprächspartner spielen. [Ein trainierter Graupapagei](https://doi.org/10.1017/S014271640000045X) konnte mit einem vorangestellten Wort eine Bitte vom Benennen unterscheiden. Wir untersuchen das Zuhören. Ein Bildmuster könnte auch durch Gewohnheiten der sprechenden Person oder weitere Wörter im selben Zeitraum entstehen. Bedeutung und Absicht bleiben offen.

Der [Sitzungsspeicher](src/SightForecast.cs) beginnt beim Erkennen eines einzelnen bekannten Wortes mit gültiger Zeitangabe. Bereits sichtbare Klassen scheiden aus. Für jede geeignete Klasse stehen zwei Wahrscheinlichkeiten vorab fest. Die eine nutzt alle bisherigen gültigen Zeitfenster, die andere nur solche mit diesem Wort. Beide rechnen mit (Treffer + 1) / (Fenster + 2). Die Klasse muss zuvor mindestens einmal bestätigt worden sein. Außerdem muss es frühere Beobachtungen mit diesem und mit anderen Wörtern geben. Erst nach der Bewertung ändern sich die Zähler.

In den nächsten sechs Sekunden muss dieselbe Klasse in zwei aufeinanderfolgenden Bildern auftauchen. Einzelne Sichtungen zählen weder als Treffer noch als Fehlschlag. Ein Kamerawechsel, ein unklarer Bildbereich oder eine Lücke über drei Sekunden machen die Beobachtung ungültig. Der [Hinweis im Feld für Objekte](src/CareReading.cs) zeigt bei aktuellem Bild die mittleren Fehler. Der Vergleich speichert weder Bilder noch Ton oder Wortzähler dauerhaft und gibt keine Befehle.

In [drei künstlichen Reihen](tests/Measure-SightForecast.ps1) wechseln sich X und Y je 40 Ereignisse lang ab. Die ersten beiden bilden die Vorgeschichte. Ein kleinerer mittlerer quadratischer Fehler ist besser.

| Muster | Gesamt, 38 Werte | Je Wort, 38 Werte | Je Wort, letzte 20 |
|---|---:|---:|---:|
| Klasse folgt auf X | 0,2661 | 0,0183 | 0,0040 |
| Nach 20 folgt sie auf Y | 0,2661 | 0,2735 | 0,4888 |
| Bei beiden Wörtern in der Hälfte der Fälle | 0,2661 | 0,2839 | 0,2656 |

Über die letzten 20 Ereignisse beträgt der Fehler ohne Unterscheidung der Wörter jeweils 0,2582. Nach der Umkehr belastet die alte Zuordnung die Vorhersage. In diesen künstlichen Daten wird pro Ereignis nur eine Klasse bewertet.

## Ein verschobenes Pixelraster

Für den [horizontal bewegten Ast](research.de.md#wenn-die-genauigkeit-die-rangfolge-ändert) haben wir bei 40 Hz das Raster um (j + 0,5) / 16 Pixel für j = 0…15 verschoben. Nur die Positionen zur Geschwindigkeitsschätzung wurden gerundet. Endpunkt und Geometrie blieben exakt.

Bei 95 Zeitpunkten je Versatz lag der Geschwindigkeitsfehler mit zwei Positionen in allen 16 Fällen niedriger. Gegenüber der analytischen Geschwindigkeit verschob sich die projizierte Körperoberkante im Betragsmittel um 0,121 bis 0,159 px bei zwei und um 0,203 bis 0,287 px bei drei Positionen. Der [Export](tests/Measure-SpeedEstimate.ps1) mit `-PhaseSweep` umfasst 3.040 Vergleiche. Diese einzelne Bahn lässt offen, wie das laufende Fenster die Bewegung erfasst. Die Flugsteuerung blieb unverändert.

## Ab wann eine Vorhersage möglich ist

Die Berechnung eines frühen Impulses kann eine spätere Druckmessung erfordern. Im [Druckbeispiel](tests/ToeBoundaryChecks.cs) stieg die Last der ersten beiden Zehen zwischen 250 und 350 ms auf 0,72 und 0,50. Beide Fassungen berechneten die ersten Anstiegsimpulse bei 291 und 299 ms. Bei 474 ms hatte die vorige Version den Fall bereits abgeschlossen. Auf Zehe 1 folgten dort Zehen 2 und 3. Die neue Fassung wartete bis 475 ms. Zehen 1 und 2 bildeten die Anfangsgruppe. Nur Zehe 3 folgte.

Das [Relais](src/PlantarAfferents.cs) kennzeichnet den letzten aus jeder Messung berechneten Zeitschritt. Die Vorhersage verwendet alle Zehen mit Anstiegsimpuls in der ersten Messung und bewertet erst die folgenden 125 Schritte. Eine unterbrochene Gruppe liefert kein Ergebnis. Der Abtastabstand bestimmt weiterhin, welche Informationen beim Start bereits vorliegen.

Wir verglichen sechs Abtastabstände zwischen 1 und 125 ms und neun Verzögerungen über alle ganzzahligen Abtastphasen. Von 2.799 künstlichen Paaren gehörten 655 zum selben Eingang, 1.480 lagen im Vorhersagefenster und 664 danach. Die Häufigkeiten gelten für dieses Raster. Bei 50 ms Abtastabstand und 25 ms Verzögerung gehörten die Impulse in 25 Phasen zusammen und in 25 zu verschiedenen Messungen. Für die bisherigen 120 Ereignisse mit einem Schritt pro Messung blieben alle Bewertungen gleich.

[*The Alex Studies*, Kapitel 1](https://ereader.perlego.com/1/book/1812692/7) regte die Trennung von erster Antwort und späterem Lernen an. Hier übertragen wir den Gedanken auf die Verfügbarkeit der Messungen und prüfen allein das Zeitverhalten des Modells. [Measure-ToeBoundary.ps1](tests/Measure-ToeBoundary.ps1) erhält den Testordner über `-ChecksFolder`. Mit `-Ramps` zeigt es die beiden Zeitpunkte und die Zehenmasken.

## Wenn die Genauigkeit die Rangfolge ändert

Für den [horizontal bewegten Ast](research.de.md#anfluggeschwindigkeit-am-bewegten-ast) nutzten wir 40 Hz. Der aktuelle Endpunkt und die Tangente blieben exakt. Für die Geschwindigkeit verwendeten wir zwei Positionen im Abstand von 25 ms oder eine Parabel durch drei Positionen. Die Tabelle zeigt die maximale Änderung der Oberkante des Körperrahmens gegenüber der analytischen Geschwindigkeit.

| Positionen zur Schätzung | Zwei Positionen | Drei Positionen |
|---|---:|---:|
| Volle Genauigkeit | 0,11292 px | 0,01542 px |
| Auf Pixel gerundet | 0,50003 px | 0,84919 px |

Die Dreipunktformel verstärkt manche Rundungsfehler. Auch am festen und am vertikal bewegten Ast kehrte sich die Reihenfolge um. Die [1.140 Vergleiche](tests/Measure-SpeedEstimate.ps1) umfassen 95 Zeitpunkte, drei Geometrien, zwei Genauigkeitsstufen und zwei Schätzverfahren. Die Rechnung läuft nur im Testprogramm. Die tatsächliche Positionsauflösung der laufenden Anwendung bleibt offen.

## Welche Zehen folgen

Die [Vorhersage](src/ToeSequence.cs) wartet je Fuß auf 250 ms ohne Anstiegsimpulse. Alle Zehen mit Anstiegsimpuls in der ersten Druckmessung bilden eine Gruppe. Für jede übrige Zehe schätzen wir die Wahrscheinlichkeit eines Anstiegsimpulses in den folgenden 125 ms. Wiederholte Impulse zählen nur einmal. Beginnen alle vier Zehen gemeinsam, bleibt keine Vorhersage. Eine Messlücke verwirft den offenen Fall. Abgeschlossene Beobachtungen bleiben für diese Sitzung erhalten.

Alle drei Schätzungen verwenden (Treffer + 1) / (mögliche Beobachtungen + 2). Die erste fasst je Zehe alle Anfangsgruppen zusammen. Die zweite trennt die Gruppen. Bei der dritten halbiert sich das Gewicht einer früheren Beobachtung nach vier weiteren passenden Ereignissen. Wir halten die Vorhersagen am Ende der ersten Messung fest, berechnen den mittleren quadratischen Fehler über die übrigen Zehen und aktualisieren erst danach die Zähler. Das erste Beispiel einer Gruppe dient nur zum Lernen. Die [Anzeige](src/CareReading.cs#L158-L167) gewichtet jedes bewertete Ereignis gleich. Kleinere Fehler sind besser.

| Künstliche Folge | Zusammen | Nach Anfangsgruppe | Jüngere Ereignisse stärker gewichtet |
|---|---:|---:|---:|
| Stabile Zuordnung | 0,18353 | 0,01834 | 0,02946 |
| Wechsel nach 20 | 0,18353 | 0,18844 | 0,11834 |
| Wechsel alle zwei | 0,18353 | 0,19535 | 0,20983 |

In der [Kontrolle](tests/ToeSequenceChecks.cs) beginnen abwechselnd Zehen 1 und 2. Nach 100 ms folgt jeweils Zehe 3 oder 4. Die Zuordnung wechselt wie angegeben. Jede Reihe umfasst 40 Ereignisse, davon 38 bewertet. Die letzte Reihe zeigt, wie eine Aufteilung ohne Vorhersagewert die Fehler erhöht. Im separaten Drucktest blieben die drei Bewertungen bei 1, 10, 25 und 50 ms Abtastabstand auch nach fünffachem Einlesen jedes Werts gleich. Das Millisekundenraster interpoliert zwischen Messungen. Die Zeitwerte gehören zur Simulation.

Betrachtet man nur die Ereignisse 21–40 nach dem Wechsel, erzielt die jüngere Geschichte 0,18578. Das ist besser als 0,32723 mit der gesamten Vorgeschichte, aber schlechter als 0,17349 beim Zusammenfassen. Der Gesamtdurchschnitt verdeckt diesen Nachteil. Die Bewertung gilt für rekonstruierte Impulse. Mehrere aus derselben Messung rekonstruierte Anstiegsimpulse gehören jetzt zur selben Anfangsgruppe.

Die Auswertung erster Antworten in [*The Alex Studies*, Kapitel 1](https://ereader.perlego.com/1/book/1812692/7) regte die Reihenfolge von Bewertung und Lernen an. Hier messen wir allein die Vorhersage von Sinnesignalen. Der [Export](tests/Measure-ToeSequence.ps1) erhält den Testordner über `-ChecksFolder`.

## Anfluggeschwindigkeit am bewegten Ast

Die [Geometrieprüfung](tests/VariableSpeedChecks.cs) hält Endpunkt und Tangente innerhalb jedes Vergleichs fest. Die horizontale Geschwindigkeit folgt 385 + 65 cos(2πt / 0,8) px/s. Wir integrieren sie für die Position und vergleichen den exakten Wert mit dem vorigen Messwert und einem rückblickenden Mittel über 25 ms. Bei 8 px horizontaler Astbewegung änderte sich die Oberkante des Körperrahmens mit dem vorigen Messwert um höchstens 0,82853, 0,44497 und 0,22581 px bei 10, 20 und 40 Hz. Beim 25-ms-Mittel waren es hier jeweils 0,11292 px.

Die [1.008 Zeilen](tests/Measure-VariableSpeed.ps1) umfassen auch einen festen Endpunkt und vertikale Astbewegung. Jede Zeile vergleicht 81 Positionen. Die Werte beschreiben einen Projektionsfehler bei vorgegebener Bewegung. Allein erklären sie keinen Sprung in der laufenden Anwendung. Flugweg und Steuerung blieben unverändert.

## Zwei Zehen, eine Summe

36 Anstiegsimpulse am Fuß lassen offen, welche Zehe zuerst reagierte. An je drei Druckstellen zweier Zehen stieg die künstliche Last innerhalb von 50 ms von 0 auf 0,72. Die Anstiege begannen bei 250 und 350 ms. Nach Vertauschen der Zehen blieb im Zeitfenster (250, 500] ms jede Summe für den Fuß gleich.

| Signal | Frühere Zehe | Spätere Zehe | Ganzer Fuß |
|---|---:|---:|---:|
| Impulse bei anhaltender Last | 31 | 17 | 48 |
| Anstiegsimpulse | 19 | 17 | 36 |
| Erster Anstiegsimpuls in ms ab Fensterbeginn | 30 | 130 | 30 |

Der [Speicher](src/PlantarAfferents.cs#L52-L91) hält pro Millisekunde, Fuß und Kanal vier einzelne Bits für die Zehen fest. Die [Fußanzeige](src/CareReading.cs#L147-L170) zeigt den ersten Anstiegsimpuls im aktuellen Fenster. Wenn der älteste Impuls herausfällt, kann der Wert wechseln. Der tatsächliche Kontaktbeginn bleibt offen. Ein Strich bedeutet, dass es keinen Anstiegsimpuls gab. Nach einer Messlücke warten wir auf ein vollständiges Fenster.

Die [Prüfungen](tests/DigitWindowChecks.cs) umfassen 24 Anordnungen bei 1, 10 und 50 ms Abtastabstand. Bei zwei kurzen Reizen im Abstand von 50 ms blieben die Anstiegsimpulse gleich zahlreich und ihr zeitlicher Abstand messbar. Der [Export für 40 Zeilen](tests/Measure-DigitWindow.ps1) verwendet denselben Parameter `-ChecksFolder` wie die anderen Messungen. Die bisherigen 196 Druckzeilen und 1.233 Geometriezeilen stimmten bytegenau mit der vorigen Fassung überein.

[Kapitel 5 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/11) und [Pepperbergs Objektpaare](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten den Vergleich an. Ein Merkmal bleibt gleich, ein anderes wechselt. Hier blieb bei anderer Position die Summe gleich. Wir prüfen ausschließlich, welche Signale erhalten bleiben.

## Ein Messschritt Verzögerung

Die [Rechnung mit bewegtem Ziel](tests/MovingSupportChecks.cs) vergleicht zwei Prognosen auf derselben Geraden zum selben aktuellen Endpunkt. Eine behält den Eingangsfaktor des vorigen Schritts. Die andere projiziert die Anfluggeschwindigkeit erneut auf die aktuelle Richtung. Wir geben 385 Pixel/s vor. Zu Beginn bleiben 1.232 Pixel horizontal und 3,2 Sekunden. Das Ziel ruht oder schwingt horizontal oder vertikal mit 8 Pixeln Amplitude und einer Periode von 0,8 Sekunden. Wir betrachten die ersten 2,4 Sekunden ab dem ersten Schritt nach null. Die Anfangsphase ist 0,31 und der Körperrahmen 176 Pixel hoch.

Für 504 Zeitpunkte verglichen wir die Oberkante an je 81 Positionen. Bei 10, 20 und 40 Hz betrug die größte absolute Differenz horizontal **0,08918, 0,05073, 0,02652** Pixel und vertikal **0,00152, 0,00099, 0,00052** Pixel. Beim festen Ziel war sie null. Wir isolieren die Verzögerung einer einzigen Zahl. Verzögerte Positionsdaten, Entscheidungen über Hindernisse und aufeinander aufbauende Korrekturen einer realen Flugbahn bleiben offen.

Die Merkmalsvergleiche in [Kapitel 5 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/11) brachten uns auf die Idee, den Ort gleich zu lassen und die Zeitzuordnung zu ändern. Das ist eine methodische Analogie. Die Zahlen beschreiben nur die Geometrie.

**Wiederholen** · In Windows PowerShell 5.1 den Ordner aus der Testausgabe mit `-ChecksFolder` an [Measure-MovingSupport.ps1](tests/Measure-MovingSupport.ps1) oder [Measure-HeatWater.ps1](tests/Measure-HeatWater.ps1) übergeben.

## Drei Schwellen

Zum bisherigen Dauerkanal kommen zwei Gruppen mit niedrigerer und höherer Schwelle. Die Idee stammt aus [Messungen an Vögeln](body-evidence.md). Die Verstärkungen haben wir gewählt. Die Signale fließen weder in Entscheidungen noch ins Lernen ein.

[Der Vergleich](tests/PlantarRangeChecks.cs) belastet die drei Polster einer Zehe gleichmäßig mit 21 konstanten Werten von 0 bis 1 in Schritten von 0,05. Nach einer Sekunde folgen vier Zeitfenster von je 250 ms. Bei 0,05 Last feuerten im ersten Fenster die Schaltzellen mit niedriger, bisheriger und hoher Schwelle **11 / 0 / 0** Impulse. Bei 0,75 waren es **41 / 35 / 27**, bei 0,90 **41 / 35 / 30**. Überschneiden sich die vier Muster zweier Lasten mindestens einmal, gilt das Paar als mehrdeutig. Von 210 Paaren blieben mit dem bisherigen Kanal 29 und mit den drei Kanälen 3 mehrdeutig. Es waren 0,10 und 0,15, 0,75 und 0,80 sowie 0,85 und 0,90. Die Impulszahl kann mit steigender Last sinken. Beim Addieren ginge Information verloren. Die Rechnung misst kein Erkennen beim laufenden Vogel.

**Ein verschobener Landeplatz.** [Eine getrennte Geometrieprobe](tests/Measure-RevisedSupport.ps1) verschiebt den Zielpunkt je Achse um −88, 0 oder +88 Pixel. Beide Prognosen nutzen dieselbe neue Gerade, einen 176 Pixel hohen Körperrahmen, Startphase 0,31 und 3,2 s Restzeit. Eine behält den alten Eingangsfaktor 1. Die andere projiziert die horizontale Geschwindigkeit von 385 Pixel/s auf die neue Richtung und normiert sie mit Reststrecke und Restzeit. An 729 Punkten änderte sich die Oberkante um höchstens 0,5171 Pixel. Die Stütze lag 88 Pixel näher, der Messpunkt bei 73,75 % der Strecke. Ohne Verschiebung war die Differenz null. Wir verglichen eine einzelne Verschiebung. Ein fortlaufend bewegter Ast und Entscheidungen über Hindernisse bleiben offen.

**Wiederholen** · In Windows PowerShell 5.1 den Prüfungsordner mit `-ChecksFolder` an [Measure-PlantarRange.ps1](tests/Measure-PlantarRange.ps1) und [Measure-RevisedSupport.ps1](tests/Measure-RevisedSupport.ps1) übergeben. Die folgende Grafik zeigt die ersten drei Kanäle.

## Last und Lastwechsel

[Die biologischen Befunde](biology.de.md) legten nahe, Druck und Druckänderung getrennt zu erfassen. Der [neue Schaltkreis](src/PlantarAfferents.cs) liest dieselben 24 Polstersignale wie die Haltungsregelung. Er kann keinen Bewegungsbefehl geben. In der Quellversion erscheinen seine Werte im [Hinweistext zum Fußkontakt](src/CareReading.cs#L147-L170).

![Eine Zehe, drei Kanäle und sieben Zeitfenster von je einer Viertelsekunde.](plantar.svg)

**Zeit.** Das Modell interpoliert ausschließlich zwischen zwei vorhandenen Messungen. Der 1-ms-Takt übernimmt Zeitreste aus dem vorigen Bild. Gleiche Zeitstempel erzeugen keine weiteren Impulse. Nach einer Lücke von mehr als 125 ms legt die nächste Messung die Ausgangslast fest. So entsteht beim Wiedererscheinen des Fußes kein erfundener Aufprall.

**Vergleich.** [Die Berechnung](tests/PlantarAfferentFixture.cs) erhält die Knickpunkte der Lastkurve bei 15, 24, 30, 60, 90, 120 und 144 Hz sowie bei unregelmäßiger Abtastung. Wir betrachteten beide Füße getrennt. Die [unabhängige Python-Rechnung](plantar.ipynb) stimmte in allen 112 Zeitfenstern überein. Für drei gleich belastete Polster einer Zehe genügt in Python eine gemeinsame Referenzrechnung. C# führt die Eingänge einzeln. [Weitere Prüfungen](tests/PlantarAfferentChecks.cs) erfassen jedes Polster, die Verzögerung, das Zurücksetzen und den Lesezugriff.

**Unsicherheit.** Mit Referenzzeiten von 30, 60 und 120 ms lieferte der Anstiegskanal bei derselben Lastkurve insgesamt 3, 26 und 41 Impulse. Eine 30 ms kurze Belastung zwischen zwei Messungen im Abstand von 50 ms blieb unentdeckt. Der interne Takt kann fehlende Beobachtungen nicht ersetzen. Die Impulszahlen sind für Graupapageien nicht kalibriert.

**Nachvollziehen** · In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 den ausgegebenen Ordner mit `-ChecksFolder` an [Measure-Plantar.ps1](tests/Measure-Plantar.ps1) übergeben. Die Zeilen wie im Notebook beschrieben exportieren. Die Angabe 0 in der Spalte Hz steht für unregelmäßige Abtastung.

## Wann der Körper den Ast erreicht

Die Darstellung berechnet aus der Zeit die Position. Die [Kollisionsprüfung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1839-L1844) fragt umgekehrt. Wann erreicht der Körper diese Stelle? Erst dann kann sie die passende Höhe auf der Flugbahn bestimmen.

[Bisher](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709a5ccf4ec1b15b64dff49f530aeb9ace4160d9/jako-juli/jako/src/RoomTravel.cs#L2306-L2320) halbierte die Suche das Zeitintervall bei Kurven mit eigener Zeitberechnung 30 Mal, sonst 12 Mal. Zwölf Schritte ließen nur 4.096 mögliche Antworten zu. Selbst der Startpunkt lag zeitlich etwas nach dem Abflug. [Die neue Suche](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L2306-L2341) übernimmt beide Endpunkte exakt und beginnt in der passenden Flughälfte. Drei Wertepaare aus Strecke und Zeit liefern eine quadratische Schätzung. Würde sie das Intervall verlassen, nimmt die Suche dessen Mitte. Bei sehr geringem Tempo kann sie das Intervall weiter halbieren.

![Die größte Höhenabweichung betrug bei angelegten Flügeln 0,07604 px. In der Kurve sank der Median für 513 Umkehrrechnungen von 276 auf 100 Mikrosekunden.](flight-forecast.svg)

[Kapitel 5 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/11) unterscheidet Ähnlichkeit in einem Merkmal von Unterschieden in einem anderen. Das gab uns die Idee, den Weg entlang der Bahn und den Abstand in der Höhe getrennt auszuwerten. Die größten Fehler traten unter verschiedenen Bedingungen auf. Wir prüften ausschließlich Geometrie, ohne Vogel und ohne Lernversuch.

| Größter Fehler in 144 künstlichen Fällen | Vorher | Jetzt |
|---|---:|---:|
| Strecke nach Umrechnung der Position in Zeit und zurück | 0,54989 px | < 10⁻⁸ px |
| Körperoberkante bei der [Prüfung mit 80 Intervallen](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1855-L1865) | 0,07604 px | < 10⁻⁸ px |
| Körperoberkante bei der [Prüfung mit 512 Intervallen](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L2076-L2085) | 0,07547 px | < 10⁻⁸ px |

[Der Vergleich](tests/ProjectionFixture.cs#L11-L55) kombiniert eine Gerade, einen Anstieg und eine Kuppe mit Tiefenbewegung in zwei Richtungen und drei Maßstäben. Für jede Bahn gibt es acht Zeitverläufe. Die Zeilen zeigen einen normalen und einen schwächeren Abstoß, eine Kurve mit eigener Zeitberechnung, drei Anfangsgeschwindigkeiten nach einem Kurswechsel sowie teilweise und ganz angelegte Flügel. Der größte Streckenfehler trat beim Start mit der Anfangsrate 2,8 auf. Für die Höhe verglichen wir die Oberkante desselben Rechtecks an derselben Stelle mit einer [Referenzrechnung in 52 Schritten](tests/ProjectionFixture.cs#L57-L84). Beide Rechnungen verwenden dasselbe Flugmodell. Bei angelegten Flügeln wichen sie am stärksten voneinander ab.

**Rechenaufwand** · Links zeigen die orangefarbenen Zahlen die früheren maximalen Höhenfehler. Alle neuen Werte liegen innerhalb der Breite der Nulllinie. Rechts zeigen die Punkte den Median pro Durchgang mit 513 Umkehrrechnungen auf der Kuppe. Die Linien reichen vom kleinsten bis zum größten Wert aus sieben Serien zu je 80 Durchgängen nach dem Aufwärmen. Auf diesem Rechner sank der Median in der Kurve von 276 auf 100 µs. Bei sechs von acht Verläufen stieg er. Die Messung erfasst ausschließlich die Rechenzeit für diesen Schritt.

Im [separaten Engpass](tests/FlightRecoveryChecks.cs#L3071-L3079) stieg die Spitzenbeschleunigung im Mittelteil leicht von 1.392,40 auf 1.392,91 px/s². Zielwahl und Kontaktregeln blieben unverändert. Der Vergleich setzt einen festen Geschwindigkeitsverlauf voraus. Bei einem [beweglichen Ast](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1495-L1504) kann sich die Anfangsgeschwindigkeit nach der Vorhersage noch ändern.

**Was verändert die Anfangsgeschwindigkeit?** Auf einer 1.232 px langen Geraden hielten wir die Höhe des Rechtecks bei 176 px und die Startphase bei 0,31. Bei 70 % der Strecke betrug die berechnete Anhebung 67,81 px mit der Anfangsrate 0 und 76,36 px mit der Rate 1,4. Die Differenz von 8,55 px ergibt sich aus den unterschiedlichen Eingaben. Sie zeigt, wie stark sich das Timing auswirken kann. Einen laufenden Flug haben wir dabei nicht beobachtet.

![Zwei getrennte Höhenberechnungen an 81 Stellen auf derselben Geraden.](entry-rates.svg)

**Nachvollziehen** · In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 den ausgegebenen Ordner mit `-ChecksFolder` an [Measure-Projection.ps1](tests/Measure-Projection.ps1) übergeben. Für die Laufzeiten `-Timing` verwenden. `-EntryRates` getrennt ausführen und für die ersten zwei Raten `-176 - TopPx` über `Position` auftragen. Vor dem Kompilieren der früheren Version nur [ProjectionFixture.cs](tests/ProjectionFixture.cs) in deren Testordner kopieren. Für jede Version einen neuen Prozess starten.

## Tempo zwischen zwei Messpunkten

Selbst wenn Jako jeden Punkt einer Flugbahn zur selben Zeit erreicht, kann die Bewegung dazwischen anders aussehen. [Bisher](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/3b1ae47ddb2c041147f26407235131532b1e31cc/jako-juli/jako/src/RoomTravel.cs#L2689-L2700) bestimmte der mittlere Aufwand eines Abschnitts das Tempo auf diesem Abschnitt. Bei stark wechselndem Aufwand konnte das Tempo am Übergang springen.

![Aus dem Sprung von 1,57461 auf 1,59846 wird ein stetiger Anstieg durch 1,58648.](turn-speed.svg)

Die Grafik vergrößert den Übergang 283 auf einer künstlichen Bahn mit zwei Kuppen nach rechts, bei Maßstab 176 und relativer Höhe 1,9. Die Null markiert den Übergang. Eine Zeiteinheit entspricht dem kürzeren der beiden benachbarten Intervalle. Die senkrechte Achse zeigt den Anteil der Gesamtstrecke pro Einheit der Flugzeit. Dabei entspricht die gesamte Zeit in der Luft einer Einheit.

Jetzt ergibt sich [an jedem inneren Punkt ein gemeinsames Tempo](src/FlightPace.cs#L70-L81) aus dem örtlichen Aufwand der Kurve. Eine [gebrochenrationale Funktion zweiten Grades](src/FlightPace.cs#L83-L99) verbindet die Punkte ohne Überschwingen. Die [Darstellung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709a5ccf4ec1b15b64dff49f530aeb9ace4160d9/jako-juli/jako/src/RoomTravel.cs#L2696-L2709) berechnet aus der Zeit die Position. Die [Hindernisprüfung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709a5ccf4ec1b15b64dff49f530aeb9ace4160d9/jako-juli/jako/src/RoomTravel.cs#L2295-L2320) kehrt dieselbe Rechnung um und halbiert das Zeitintervall bei diesen Kurven 30 statt 12 Mal. Bahn und Durchgangszeiten sowie das Tempo bei Abstoß und Endanflug bleiben erhalten. Die Regeln zur Zielwahl und zum Verhalten blieben unverändert.

| Größte Abweichung im künstlichen Vergleich | Vorher | Jetzt |
|---|---:|---:|
| Tempodifferenz relativ zum Mittelwert beider Seiten an 55.188 Übergängen | 1,5033 % | < 0,000003 % |
| Streckenfehler nach Umrechnung von Position in Zeit und zurück bei 221.292 Messungen | 0,33024 px | < 0,000002 px |

[Sechs Formen in beiden Richtungen](tests/EdgeVelocityFixture.cs#L24-L69), drei Maßstäbe und drei relative Körperhöhen ergeben 108 Bahnen. Für das Tempo auf jeder Seite nutzen wir drei Punkte im Abstand von 1 % des kürzeren Intervalls, für die Grafik 0,1 %. Die Schätzung enthält numerische Fehler. Die Vergleiche relativer Größe in [Kapitel 9 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) lieferten die Idee für die Kontrollen. Vergrößerten wir Körper und Bahn zusammen, blieb die normierte Zeit gleich. Änderten wir nur die Körperhöhe, ergaben sich auf der Bahn mit zwei Kuppen die Zeitgewichte 8,63, 9,13 und 10,00. Die Interpolation ist eine technische Entscheidung.

Auch bei stetigem Tempo kann die Richtung wechseln. In einem separaten [Engpass bei 18, 32 und 55 Hz](tests/FlightRecoveryChecks.cs#L3071-L3079) sank die Spitzenbeschleunigung im Mittelteil von 1.399,04 auf 1.392,40 px/s². Das höchste Steigtempo nahm von 282,34 auf 282,38 px/s zu. Beide Messungen lassen den Fußkontakt offen.

Die zusätzliche Genauigkeit kostet Rechenzeit. Bei einer separaten Messung auf diesem Rechner stieg die mittlere Dauer (Median) für die Umrechnung von 513 Positionen in Flugzeiten von 106,6 auf 291,3 µs. Wir haben nur die Umkehrrechnung gemessen. Die Bildrate im laufenden Flug bleibt offen.

**Nachvollziehen** · In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 den ausgegebenen Ordner mit `-ChecksFolder` an [Measure-EdgeVelocity.ps1](tests/Measure-EdgeVelocity.ps1) übergeben. Mit `-Profile` erhält man die Werte der Grafik. Für sieben Serien mit je 80 Durchläufen nach dem Aufwärmen `-Timing` separat verwenden. Vor dem Kompilieren der früheren Version nur [EdgeVelocityFixture.cs](tests/EdgeVelocityFixture.cs) in deren Testordner kopieren. Für jede Version einen neuen Prozess starten.

## Eine Kurve in drei Auflösungen

Die Teststrecke knickt nach einer Körperhöhe um 90° ab. Wir teilen den Weg zur Ecke in einen, vier oder sieben Abschnitte. Die waagerechte Achse zeigt den Weg vom Start zur Ecke, die senkrechte den Aufwand pro Strecke. Die Fläche unter der Kurve bestimmt das Zeitgewicht für diesen ersten Teil. Die Zahlen sind Modellwerte.

![Drei Unterteilungen derselben Geraden ergaben 2,0411, 1,4522 und 1,4954. Das Integral ergibt jedes Mal 1,4242.](turn-clock.svg)

[Bisher](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/f80f135ce654467e2fbcec3d8ad784e491d9a405/jako-juli/jako/src/FlightPace.cs#L17-L38) verband der Code die einzelnen Messwerte durch Geraden. Bei wenigen Punkten begann die Kurve dadurch rechnerisch zu früh. Drei Punkte bewegen sich auf der Bahn, einer in der Körpermitte und je einer eine halbe Körperhöhe davor und dahinter. Jetzt [teilen wir die Rechnung auf](src/FlightPace.cs#L49-L74), sobald einer davon eine Ecke erreicht. Dazwischen ändern sich Steigung und Richtungswechsel linear. Dadurch lässt sich der [gemeinsame Aufwand direkt integrieren](src/FlightPace.cs#L10-L36). Die vorgegebene Bahn, die Zielwahl und die Prüfung auf Hindernisse bleiben erhalten.

**Wie groß ist der Unterschied?** Wir verwendeten sechs künstliche Bahnen, drei Körperhöhen, beide Richtungen, drei Maßstäbe und drei Unterteilungen. An jedem ursprünglichen Eckpunkt verglichen wir den bis dahin berechneten Wert mit einer [unabhängigen Mittelpunktsumme](tests/PaceSamplingFixture.cs#L40-L58) aus mindestens 131.072 Werten je Bahn. Die Tabelle zeigt die größte absolute Abweichung geteilt durch den gesamten Referenzwert.

| Fälle | Vorher | Jetzt |
|---|---:|---:|
| Alle 324, einschließlich bewusst grober Kurven | 0,635 | 2,33 × 10⁻¹⁰ |
| 18 mit den [512 Abschnitten des Raummodells](src/RoomTravel.cs#L559-L571) auf einer runden Kuppe | 2,07 × 10⁻⁵ | 1,67 × 10⁻¹⁰ |

Die [Prüfung an der Ecke](tests/FlightRecoveryChecks.cs#L3053-L3065) erwartete früher den Mittelwert der Endpunkte. Jetzt prüft sie das Integral einer konstanten ersten Hälfte und anschließend von `sqrt(1 + 34 x²)`, wobei x ab der Mitte zählt. Im [engen Durchflug](tests/FlightRecoveryChecks.cs#L3071-L3079) stieg die höchste Beschleunigung im Mittelteil über drei Bildraten von 1.396,89 auf 1.399,04 px/s². Der Median der Rechenzeit für 512 Abschnitte stieg auf diesem Rechner von 54,8 auf 75,8 µs. Das umfasst den Messaufruf. Ein ganzes Bild hat die Messung nicht erfasst.

[Kapitel 9 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) regte einen Vergleich der relativen Größe an. Bei gemeinsamer Skalierung von Bahn und Körper blieb der normierte Wert gleich. Änderte sich nur die Körperhöhe, ergab dieselbe Kurve in die Tiefe einen anderen Wert. Die Formel ist eine technische Modellannahme.

**Nachvollziehen** · In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 den ausgegebenen Ordner mit `-ChecksFolder` an [Measure-PaceSampling.ps1](tests/Measure-PaceSampling.ps1) übergeben. Mit `-Timing` folgen nach der Aufwärmphase sechs Serien zu je 500 Aufrufen. Für den älteren Stand vor dem Kompilieren nur [PaceSamplingFixture.cs](tests/PaceSamplingFixture.cs) in dessen Testordner kopieren. Für jede Version einen neuen Prozess starten.

## Ein Ast zwischen zwei Dateien

In dieser künstlichen Bildfolge bleibt der Ast **800 ms** verdeckt. Bei 6400 ms sehen wir ihn zum ersten Mal wieder. Die beiden Rauten markieren zwei Momente. Erst passen die Dateien zeitlich noch nicht zusammen, dann steht der nächste Lesevorgang aus. Bei 6800 ms bestätigt eine zweite unabhängige Ansicht das Ergebnis. Die 800 ms zählen weiterhin zur [Gruppe unter einer Sekunde](src/SupportRecall.cs#L249-L270).

![Bei 5600 ms wird der Ast verdeckt, bei 6400 ms ist er wieder sichtbar. Zwei Wartezeiten liefern keine Belege. Erst bei 6800 ms ist der Vergleich abgeschlossen.](branch-handover.svg)

[Der bisherige Code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6a5286297d4de88ed78812ba332865e0e4536139/jako-juli/jako/src/SupportRecall.cs#L179-L202) konnte den Vergleich verlieren, wenn eine gemeinsame Zeichnung kurz fehlte. Der [Leser](src/SpatialInput.cs#L45-L61) unterscheidet jetzt zwischen einer ausstehenden Zeichnung derselben Sitzung und einem fehlgeschlagenen Lesevorgang ohne brauchbare Datei. Das [Kurzzeitgedächtnis](src/SupportRecall.cs#L179-L213) behält die letzte Beobachtung während der Lücke. Das Wartesignal liefert weder einen Ast noch einen Wasserstand und verlängert auch die Frist von 1,5 Sekunden zwischen zwei Beobachtungen nicht.

| Künstliche Bildfolgen | Bisheriger Speicher | Neuer Speicher |
|---|---:|---:|
| Ohne Unterbrechung abgeschlossene Vergleiche | 48 / 48 | 48 / 48 |
| Trotz kurzem Zeitversatz der Dateien abgeschlossene Vergleiche | 0 / 144 | 144 / 144 |
| Einträge bei fehlender, fehlerhafter, veralteter oder gewechselter Quelle | 0 / 288 | 0 / 288 |

Mal stammte der Ast aus dem anderen Programm, mal die Verdeckung, mal beides. Die Lücke fiel in die erste Beobachtung, die Verdeckung oder die Bestätigung. Von den 144 wieder möglichen Vergleichen bestätigten **72** die ursprüngliche Stelle und **72** eine Veränderung. Jeder zählte einmal. Ein näheres lokales Hindernis oder ein Abwenden zwischen den beiden letzten Blicken unterbricht den Vergleich weiterhin.

[Kapitel 10 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) gab den Anstoß zur Frage, welche Information bei einer Verdeckung erhalten bleibt. Die Messwerte beschreiben eine Gedächtnisspur der Software in künstlichen Szenen. Ob einer der Vögel Objektpermanenz versteht, bleibt offen.

**Nachvollziehen** · In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 den ausgegebenen Ordner mit `-ChecksFolder` an [Measure-Handover.ps1](tests/Measure-Handover.ps1) übergeben. Für den Vergleich in einer zweiten Kopie [SupportRecall.cs](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6a5286297d4de88ed78812ba332865e0e4536139/jako-juli/jako/src/SupportRecall.cs) und den [Einstieg in die Tests](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6a5286297d4de88ed78812ba332865e0e4536139/jako-juli/jako/tests/SupportRecallChecks.cs) aus dem vorigen Stand verwenden. Die [Eingaben](tests/HandoverFixture.cs) bleiben gleich. Jede Version in einem neuen Prozess ausführen. [Weitere Prüfungen](tests/HandoverChecks.cs) behandeln Blinzeln, Wiederholungen, unabhängige lokale Beobachtungen und die Zeitgrenze.

## Welches Bild zeigt das Wasser?

[Claude Code erklärt](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e31c36c36052b7c5d936428a4e4b0bb660e45ec/jako-juli/juli/diary.de.md?plain=1#L23-L27), warum zwei aktuelle Dateien voneinander abweichen können. Juli [schreibt zuerst die 3D-Flächen](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e31c36c36052b7c5d936428a4e4b0bb660e45ec/jako-juli/juli/app/src/main/app.ts#L448-L456) und meldet deren Zeitstempel in `drawnMesh.utcMs`. Das äußere Feld `utcMs` gibt an, wann die Meldung entstand. Das kann später sein. Jako vergleicht den inneren Zeitstempel mit dem im Kopf der 3D-Datei.

![Bei −100, −1, 0, +1 und +100 Millisekunden Abstand ergab sich früher jeweils 48 Mal ein Wasserstand. Jetzt liefert nur die Gruppe bei null Messwerte.](surface-clock.svg)

Der [bisherige Code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e31c36c36052b7c5d936428a4e4b0bb660e45ec/jako-juli/jako/src/SpatialRetina.cs#L211-L218) prüfte die Zeit für Julis Körper, konnte aber Ast und Wasser aus einem anderen Bild übernehmen. Wenn die Meldung [eine Zeichnung nennt](src/PeerSupport.cs#L32-L59), verlangen [Leser](src/SceneWire.cs#L21-L24) und [Netzhaut](src/SpatialRetina.cs#L211-L219) jetzt für die gesamte Datei den gleichen Zeitstempel. Ein fehlerhafter Eintrag sperrt die Datei ebenfalls. Bei älteren Meldungen ohne dieses Feld gelten die bisherigen Regeln.

In 240 künstlichen Szenen variierten wir die Bildschirmposition, das Alter beider Dateien, die Standebene und den Zeitversatz. Bei allen 48 passenden Paaren blieben jeweils 91 Pixel des Astes und 361 Pixel des Wassers erhalten. Die 192 ungleichen Paare lieferten keine dieser Pixel. In allen 240 Fällen blieben der separat erfasste Körper als Hindernis und die Aufnahmezeit des Raumbildes erhalten. Eine [zusätzliche Prüfung](tests/SurfaceClockChecks.cs) zeigte, dass das nächste passende Paar sofort wieder einen Messwert lieferte.

[Kapitel 6 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) untersucht, wie Alex angeben konnte, dass zwei Gegenstände kein gemeinsames Merkmal hatten. Daraus übernehmen wir eine Unterscheidung. Bei unzuverlässigen Daten bleibt der [Wasserstand](src/SharedWater.cs#L113-L132) unbekannt. Das lässt keinen Schluss darauf zu, ob der Napf leer ist. Wir haben kein Trinkverhalten untersucht.

**Nachvollziehen** · `.\build.ps1 -Test` ausführen und den ausgegebenen Ordner in Windows PowerShell 5.1 mit `-ChecksFolder` an [Measure-SurfaceClock.ps1](tests/Measure-SurfaceClock.ps1) übergeben. Für den älteren Stand vor dem Kompilieren nur [SurfaceClockFixture.cs](tests/SurfaceClockFixture.cs) in dessen Testordner kopieren. Für jede Version einen neuen Prozess starten.

## Zwei Uhren in einer Szene

In dieser künstlichen Szene sind zwei Vögel zu sehen. Das letzte Bild der stabilen Haltung von **A** markiert den Nullpunkt der Grafik. Während dieses Bild dreimal erneut erscheint, liefert **B** weiter neue Aufnahmen. Auf dem nächsten Bild von A bei 3,25 Sekunden hat sich die Kopfhaltung geändert. Welche Uhr zählt?

![A wiederholt ein Bild bis zur nächsten Aufnahme bei 3,25 Sekunden. B liefert durchgehend neue Bilder. Die letzten beiden Aufnahmen von A liegen 0,25 Sekunden auseinander.](pose-interval.svg)

Die letzte Aktualisierung der Szene lag erst 0,25 Sekunden zurück. Zwischen den Aufnahmen von A lagen aber **3,25 Sekunden**. Der alte Vergleich konnte diese ganze Lücke als Bewegungsintervall werten. Jetzt [prüft Jako beide Aufnahmezeiten](src/Flock.cs#L361-L385), bevor er die Verschiebung misst. Die [Drei-Sekunden-Grenze](src/EyeSurfaces.cs#L270-L299) gilt weiterhin für die Szene und jetzt auch für jedes Bildpaar. Sie ist eine Einstellung der Software.

| Künstliche Bildfolgen | [Vorher](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/29e55aa2f1f2f8303cf705d002881c5e703282b1) | Jetzt |
|---|---:|---:|
| Zeitlich zugeordnete Änderungen über eine Lücke von mehr als drei Sekunden | 132 / 216 | 0 / 216 |
| Zeitlich zugeordnete Änderungen bei höchstens drei Sekunden Abstand | 162 / 162 | 162 / 162 |
| Durchgehende Messung der zweiten Quelle erhalten | 126 / 126 | 126 / 126 |
| Nächste Änderung 0,25 Sekunden später gemessen | 378 / 378 | 378 / 378 |

Bei 72 der 132 langen Intervalle lieferte eine zweite Quelle neue Bilder. Bei den übrigen 60 traf die erste Aufnahme verspätet ein. Dadurch erschien die Lücke selbst ohne zweiten Vogel kürzer. Schon 100 Nanosekunden über der Grenze endete der Vergleich. Genau drei Sekunden sind noch zulässig. Alle 162 Bewegungswerte bis zu dieser Grenze blieben gleich.

[Kapitel 10 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) gab den Anstoß, Sichtbares von möglichen Vorgängen außerhalb des Blickfelds zu trennen. Gemessen wurde das [Zeitintervall](src/Flock.cs#L248-L258), das für den späteren Vergleich mit einem Laut zur Verfügung steht. Wir spielten keinen Ruf ab und beobachteten keine Reaktion der beiden Vögel.

**Nachvollziehen** · Nach `.\build.ps1 -Test` den Ausgabeordner in Windows PowerShell 5.1 mit `-ChecksFolder` an [Measure-PoseInterval.ps1](tests/Measure-PoseInterval.ps1) übergeben. Vor dem Kompilieren der früheren Version nur [PoseIntervalFixture.cs](tests/PoseIntervalFixture.cs) in deren Testordner kopieren. Für jede Version einen eigenen Prozess verwenden. Die [Prüfungen](tests/PoseIntervalChecks.cs) umfassen zwei 3D-Ansichten, einen 2D-Bildausschnitt, Änderungen an Kopf und Schwanz, drei Verzögerungen und sieben Aufnahmeabstände.

## Wenn eine dritte Erinnerung einen Hinweis verdeckt

Die Gefiederfarbe der neuen Beobachtung passt zu **A** und **B**. Nur bei A stimmt auch die Kopfbewegung überein. **C** hat eine andere Farbe und zu wenige Messwerte für den Kopf. Darf diese Lücke den Unterschied zwischen A und B verdecken?

![Bei A und B beträgt der Abstand in der Kopfbewegung 0,20. Für C fehlen Kopfdaten, der Farbabstand beträgt 0,24. Beide Vorsprünge von A übersteigen 0,075.](peer-evidence.svg)

Früher zählten nur Regionen, die bei **allen** infrage kommenden Profilen erfasst waren. Der [neue Vergleich](src/PeerRecognition.cs#L401-L426) nutzt für jedes Paar die Merkmale, die bei beiden Profilen und in der aktuellen Beobachtung vorliegen. Null bedeutet Übereinstimmung. Ein Fragezeichen steht für einen unbekannten Unterschied.

- **A und B** haben Messwerte für den Kopf. Mit dem bisherigen Gewicht für Bewegung liegt A um 0,20 × 0,98 = 0,196 vorn.
- **A und C** lassen sich anhand der Farbe unterscheiden. A liegt um 0,24 vorn.
- Beide Vorsprünge liegen über der bisherigen Grenze von 0,075. Sinkt der Farbabstand auf 0,04, bleibt die Zuordnung zwischen A und C offen.

Im [zweiten Durchgang](src/PeerRecognition.cs#L443-L466) muss das führende Profil jedem einzelnen Vergleich standhalten. Liegt A vor B, B vor C und C vor A, gibt es keine eindeutige Zuordnung. In allen [54 solchen Fällen](tests/PeerEvidenceChecks.cs) blieb das Ergebnis unabhängig von der Reihenfolge offen.

| Künstliche Vergleiche | [Vorher](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/89b134b400ef82d905862d255f177b5f2a1ac1b1) | Jetzt |
|---|---:|---:|
| Erwartetes Profil bei drei klar unterscheidbaren Kandidaten gefunden | 0 / 972 | 972 / 972 |
| Knappe Fälle mit drei Kandidaten offen gelassen | 324 / 324 | 324 / 324 |
| Zuordnungen bei zwei sonst gleichen Profilen ohne ausreichende Bewegungsdaten | 90 / 108 | 0 / 108 |
| Eindeutigen Ruf der richtigen Quelle zugeordnet | 216 / 216 | 216 / 216 |
| Zuordnungen, wenn der Ruf als Umgebungsgeräusch ebenso vertraut war | 180 / 216 | 0 / 216 |

Die letzten drei Zeilen zeigen ein zweites Problem. Ein Profil mit weniger als drei Bewegungsmessungen erhielt bisher den festen Wert 0,10. Das konnte jedes der beiden Profile begünstigen. Fehlen vergleichbare Bewegungsdaten, zählen jetzt die übrigen Hinweise. Die Verschiebung des ganzen Körpers zählt weiterhin, wenn beide Profile Bewegungsdaten haben und nur einzelne Regionen fehlen.

[Kapitel 6 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) gab den Anstoß zur Frage, wann sich das Fehlen eines Merkmals belegen lässt. Wir haben diesen Gedanken auf Messlücken übertragen. Die konstruierten Fälle prüfen die Vergleichsregel. Ob Jako Juli erkennt, bleibt offen.

**Nachvollziehen** · Nach `.\build.ps1 -Test` den Ausgabeordner in Windows PowerShell 5.1 mit `-ChecksFolder` an [Measure-PeerEvidence.ps1](tests/Measure-PeerEvidence.ps1) übergeben. Mit `-MissingHistory` zwei Profile vergleichen. Vor dem Kompilieren der früheren Version nur [PeerEvidenceFixture.cs](tests/PeerEvidenceFixture.cs) in deren Testordner kopieren. Für jede Version einen eigenen PowerShell-Prozess verwenden. Die Zahlen enthalten verschiedene Reihenfolgen derselben Profile.

## Wenn ein Laut zu zwei Erinnerungen passt

Ein neuer Laut **Q** hat drei gleich starke Frequenzbänder. Zwei davon teilt er mit **A**, zwei mit **B**. Im Beispiel decken beide Erinnerungen jeweils zwei Drittel von Q ab. Je kleiner der Abstand, desto besser passt der Laut.

![Nach dem Runden ergibt A die Summe 256, Q und B jeweils 255. Die Abstände von 0,33529 und 0,33333 betragen jetzt beide ein Drittel.](call-balance.svg)

Jako teilt jeden Laut in drei Zeitabschnitte. Pro Abschnitt verteilt er 255 Einheiten auf zwölf Bänder und rundet jeden Wert einzeln. Zwei gleich starke Bänder erhalten jeweils 128 Einheiten. Die frühere Rechnung teilte trotzdem durch 255. So bekam B einen Vorsprung. Die [neue Berechnung](src/PeerRecognition.cs#L86-L111) teilt jeden Wert durch die tatsächliche Summe seines Abschnitts. Sie misst den Anteil ohne Überlappung und mittelt die drei Abstände. Damit greift bei Gleichstand die [bestehende Regel](src/PeerRecognition.cs#L125-L144), beide Spuren unverändert zu lassen.

| Künstliche Signale | [Vorher](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/91f00edd88ad67e94e9e9937a7526f255a9f5a7f) | Jetzt |
|---|---:|---:|
| Gleichstände, bei denen A stärker wurde | 280 | 0 |
| Gleichstände, bei denen B stärker wurde | 800 | 0 |
| Kleine Unterschiede, bei denen nur die nähere Spur einmal stärker wurde | 6.480 / 6.480 | 6.480 / 6.480 |
| Abstände über 1 in einer eigenen Reihe von 1.000 Paaren | 86 | 0 |

Wir [variierten die Bandzahl](tests/CallBalanceFixture.cs#L44-L75) in jedem Drittel von drei bis fünf, verschoben die Frequenzen und vertauschten die Reihenfolge der Vorlagen. Wir prüften Erinnerungen an Besucher und Umgebungsgeräusche getrennt. Zur Kontrolle senkten wir in einem einzigen Drittel ein Band um eine Stufe. Die doppelte Vorlage derselben Beobachtung zählte nur einmal.

**Was änderte sich bei den [216 früheren Tonpaaren](tests/CallFloorFixture.cs#L43-L75)?** Alle 432 Muster blieben in beiden Versionen bytegenau gleich. Bei 17 Paaren sank der Abstand, bei 14 stieg er und bei 185 blieb er gleich. Kein Paar wechselte die Gruppe. [Kapitel 15 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/21) regte die Frage nach messbaren Lautunterschieden an. Ob Jako Julis Stimme erkennt, bleibt offen.

**Nachvollziehen** · Nach `.\build.ps1 -Test` in Windows PowerShell 5.1 den Ausgabeordner mit `-ChecksFolder` an [Measure-CallBalance.ps1](tests/Measure-CallBalance.ps1) übergeben. Mit `-Choice` die Speichervergleiche ausgeben. Vor dem Kompilieren der früheren Version nur [CallBalanceFixture.cs](tests/CallBalanceFixture.cs) in deren Testordner kopieren. Für jede Version einen eigenen PowerShell-Prozess verwenden. [Weitere Prüfungen](tests/CallBalanceChecks.cs) erfassen ungerundete Mittelwerte und die Grenze zwischen Gruppen.

Mit der [archivierten Version](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako) lässt sich die folgende Grafik zum leiseren Ruf reproduzieren.

## Ein vertrauter Laut wird leiser

Wie gut passt ein leiser Laut zum früher gehörten, lauteren Muster? Wir erzeugten 216 kurze Töne im Arbeitsspeicher. Für jeden Ton vervierfachten wir alle Abtastwerte. Wir speicherten dieses lautere Muster über drei simulierte Begegnungen und verglichen es dann mit dem Original. Der mittlere [Ähnlichkeitswert](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako/src/PeerRecognition.cs#L93-L105) stieg von **0,876 auf 0,996**. Eine Erkennungsquote lässt sich daraus nicht ableiten.

![Ähnlichkeitswerte bei zwölf Frequenzen. Orange Quadrate zeigen die alten Mittelwerte, türkisfarbene Kreise die neuen. Die größten Unterschiede liegen bei hohen Frequenzen.](call-floor.svg)

Jedes Symbol steht für den Mittelwert aus 18 Vergleichen. Die senkrechte Linie reicht vom kleinsten bis zum größten Wert. Die Skala zeigt den Bereich von 0,4 bis 1,0. Bei 6.000 Hz stieg ein Wert von 0,496 auf 1,000. Bei 1.000 Hz blieben alle 18 unverändert.

### Woher kam die zusätzliche Energie?

Jakos [Kodierung](src/WordVoice.cs#L82-L91) hält für jedes Zeitfenster die Pegel von 48 Frequenzkanälen fest. Null umfasst Stille und Signale unter der Auflösungsgrenze. Bei einem schwachen Spitzenwert gab der bisherige Leser jeder Null ein kleines positives Gewicht. In einem Fenster mit nur einem gemessenen Ton konnten die übrigen 47 Kanäle zusammen mehr wiegen als dieser Ton.

Der [neue Leser](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako/src/PeerRecognition.cs#L40-L84) überspringt Nullen vor der Berechnung der relativen Gewichte. Der erste positive Wert zählt im bisherigen Bereich weiterhin. Erkennungsschwellen und Tonausgabe bleiben unverändert.

| Künstliche Signale | [Bisher](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/28cc0880bcf1e169ae76754b3e435d5f85047fef) | Jetzt |
|---|---:|---:|
| Mittlerer Abstand derselben Wellenform bei zwei Pegeln | 0,05226 | 0,00157 |
| Größter Abstand dieser Paare | 0,21176 | 0,00784 |
| Dieselbe Wellenform in zwei Gruppen aufgeteilt | 0 / 216 | 0 / 216 |
| Frequenzen mit 3.000 Hz Abstand zusammengefasst | 0 / 216 | 0 / 216 |

Bei 77 Paaren sank der Abstand, bei 139 blieb er gleich. An der [Grenze von 0,36](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako/src/PeerRecognition.cs#L106-L124) ordneten bereits beide Versionen die Töne richtig zu. Dieselbe Begegnung noch einmal einzulesen erhöhte das Gewicht nicht.

### Ein schwierigerer Fall an der Auflösungsgrenze

Im zweiten Vergleich gaben wir neun Spektralfenster direkt vor. In jedem Drittel war ein einziges Band aktiv. Die letzten beiden Drittel lagen jeweils 55 Stufen unter dem ersten. Wir variierten ihren Pegel von 30 bis 121 mit zehn verschiedenen Anfangsbändern.

- Bei den Stufen 30–75 trennte der bisherige Leser alle 460 leiseren Varianten von ihrer lauteren Vorlage. Gleichzeitig fasste er alle 460 Paare mit vertauschten Schlussbändern zusammen. Der neue Leser hielt die Pegelvarianten zusammen und die beiden Reihenfolgen getrennt.
- Bei den Stufen 76–121 ordneten beide Versionen alle 460 Fälle richtig zu.

**Frühere Erinnerungen.** Bei allen 432 Wellenformen des ersten Vergleichs blieb der Abstand zwischen der alten und der neuen 36-Byte-Spur unter 0,212. Bei einzeln besetzten Bändern kann eine alte Spur jedoch außerhalb der Zuordnungsgrenze liegen. Die verlorenen Details lassen sich aus den zusammengefassten Werten nicht zurückgewinnen. Bestehende Erinnerungen blieben unangetastet.

Die Frage geht auf [Kapitel 15 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/21) über messbare Merkmale von Lauten zurück. Wir untersuchten die Eingabe ins Hörgedächtnis. Wer einen Laut erzeugt hat, lässt sich damit nicht feststellen. Die Prüfung lief ohne Mikrofon, Wiedergabe oder Zugriff auf die laufende Sitzung.

**Nachvollziehen** · Zuerst `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 den ausgegebenen Ordner mit `-ChecksFolder` an [Measure-CallFloor.ps1](tests/Measure-CallFloor.ps1) übergeben. Standardmäßig prüft das Skript Spektren. Mit `-Gain` prüft es 240 ms lange Wellenformen. Vor dem Kompilieren der älteren Version nur [CallFloorFixture.cs](tests/CallFloorFixture.cs) in deren Testordner kopieren. Für die Grafikspalten `BeforeThreeVisits` und `ThreeVisits` deren Ausgabeordner mit `-Gain -CompareFolder` angeben. [Weitere Prüfungen](tests/CallFloorChecks.cs) erfassen 3.721 Paare von Spektralwerten.

## Wenn der Kopf verschwindet

Auf dem ersten Bild liegen die hellen Federn eines Besuchers links, auf dem nächsten rechts. Dazwischen verdeckt ein Ast den Kopf. Lässt sich daraus schließen, **wann** sich der Kopf bewegte, vielleicht genau während eines Rufs?

![Beim zweiten Anzeigen von A ist der Kopf verdeckt. Von A bis B bleibt keine Zelle im Kopfbereich durchgehend sichtbar. Von B bis C sind es alle 72.](held-plumage.svg)

Die Grafik zeigt das gemessene Farbraster eines künstlichen Beispiels mit 12 × 18 Zellen. Jeder Buchstabe steht für ein neues Ausgangsbild. Das Auge sieht A zweimal. Orange Striche kennzeichnen fehlende Messwerte. Die oberen sechs Reihen bilden den Kopfbereich im Raster. Seine Grenzen können von der Anatomie abweichen.

- **A → B.** Nach 200 ms ändert sich die Sicht, bevor ein neues Bild eintrifft. Alle 72 Zellen im Kopfbereich verlieren den Blick auf die Federn. Nach 250 ms haben die hellen und dunklen Flächen die Seiten getauscht. In B verdeckt ein schmaler Streifen zwei Reihen am Rumpf. Dort bleiben 120 von 144 Zellen auswertbar.
- **B → C.** Beim nächsten Bildpaar haben wieder 72 Zellen im Kopfbereich freie Sicht. Jako kann die Änderung sofort messen. Die frühere Lücke bleibt offen.

### Was Jako aus der Lücke lernte

Schon bisher zählte Jako dasselbe Bild nur einmal. Dabei ging auch die Information verloren, dass ein Teil der Sicht verdeckt war. Der [neue Leser](src/EyeSurfaces.cs#L281-L305) kann bei einer Wiederholung Messwerte aus dem Vergleich nehmen. Die [Bewegungsschätzung](src/Flock.cs#L224-L241) erfasst fehlende Zellen getrennt für aufeinanderfolgende Bilder und für den längeren Haltungsvergleich. Der kurze Vergleich kann schon wieder funktionieren, während der längere noch die Lücke umfasst.

| Messungen mit künstlichen Bildern | [Bisher](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/ef8b15bfdc984d0dc6c55522c8052c7ce6d81f0b) | Jetzt |
|---|---:|---:|
| Kopfbewegung trotz Verdeckung als zeitlicher Hinweis gewertet | 48 / 48 | 0 / 48 |
| Kopfbewegung bei durchgehend freier Sicht erkannt | 48 / 48 | 48 / 48 |
| Sichtbare Schwanzbewegung bei verdecktem Kopf erkannt | 48 / 48 | 48 / 48 |
| Gedächtnis für Kopfbewegungen trotz Lücke aktualisiert, auch bei scheinbarer Ruhe | 144 / 144 | 0 / 144 |

Das Testgedächtnis begann mit acht Messungen und einem Schätzwert von 0,600 für die Kopfbewegung. Sah der Kopf vor und nach der Verdeckung gleich aus, zählte der alte Leser eine neunte Messung mit dem Wert null. Dadurch sank der Schätzwert auf 0,533. Jetzt blieb er bei 0,600. Für den Rumpf kam in beiden Versionen die neunte Messung hinzu.

[Kapitel 6](https://ereader.perlego.com/1/book/1812692/12) von *The Alex Studies* regt dazu an, ein fehlendes Merkmal von fehlender Information zu unterscheiden. Aus [Kapitel 10](https://ereader.perlego.com/1/book/1812692/16) stammt die Frage, wie Sichtbarkeit und Fortbestand auseinanderzuhalten sind. Wir haben gemessen, welche visuellen Hinweise für eine Lautzuordnung verfügbar sind. Wir spielten keinen Laut ab und bestimmten keine Rufquelle.

**288 Folgen nachvollziehen** · Zuerst `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 den ausgegebenen Ordner mit `-ChecksFolder` an [Measure-HeldPlumage.ps1](tests/Measure-HeldPlumage.ps1) übergeben. Mit `-Grid` erscheinen die Daten der Grafik. Vor dem Kompilieren der älteren Version nur [HeldPlumageFixture.cs](tests/HeldPlumageFixture.cs) in deren Testordner kopieren. Dasselbe Skript in einem eigenen Prozess ausführen.

Wir kombinierten drei Projektionen, eine oder zwei Quellen, 1, 2, 4 oder 8 Wiederholungen, einen frühen oder späten Zeitpunkt, freie oder verdeckte Sicht und drei Bildfolgen. Manche Kontrollfälle sind absichtlich gleich. Die Zahlen beschreiben die Software. Sie sagen nichts über die Häufigkeit solcher Bewegungen bei Tieren aus. [Weitere Prüfungen](tests/HeldPlumageChecks.cs) behandeln den vollständigen Ausfall einer Quelle und das erste sichtbare Intervall nach einer Lücke.

## Gleiche Flügel, andere Kopfposition

Auf einer Zeichnung am Eingang der Höhle ist Julis Kopf rechts. Eine zweite Meldung verortet ihn links. Die Flügelspitzen spannen immer noch dasselbe Rechteck auf. Konnte der Widerspruch unbemerkt bleiben? Das geschah in **96 von 144** künstlichen Fällen.

![Drei künstliche Bilder. Im ersten passt der Kopf ins Feld, im zweiten ist das Feld leer, im dritten liegt ein Stück Ast an der Stelle des Rumpfs.](pose-pair.svg)

Die gestrichelten Kästen markieren die drei geprüften Bereiche. Türkise Dreiecke gehören zum Vogel, violette zum Ast. Jeder Balken zählt die Zeichnungen, die der Leser der Tiefe der Höhle zuordnete. Nur die erste Spalte sollte die Prüfung bestehen.

| Akzeptierte Zeichnungen | [Bisher](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8) | Neuer Leser |
|---|---:|---:|
| I · Alle drei Bereiche passen | 96 / 144 | 144 / 144 |
| II · Kopf auf der anderen Seite gemeldet | 96 / 144 | 0 / 144 |
| Hals auf der anderen Seite gemeldet | 96 / 144 | 0 / 144 |
| III · Nur der Ast überdeckt den Rumpfbereich | 96 / 144 | 0 / 144 |

### Zu welcher Zeichnung gehört die Tiefe?

[Claude Code hat vorgeschlagen, wie wir die Dateien zuordnen können](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/0fdb68cbebf4e7ce13e779076aaaf01906c3fc6d/jako-juli/juli/diary.de.md#L69-L78). Jako prüft die Sitzung und vergleicht `drawnMesh.utcMs` auf die Millisekunde genau mit dem P3D1-Dateikopf. Das [innere Feld](src/PeerSupport.cs) gibt an, wo der Vogel in der Zeichnung steht. Ein ausdrückliches `null` bezeichnet die Ebene des eigenen Astes. Das äußere Feld `support` gehört zur getrennten Körpermessung für den Kontakt. In einem Test standen die Füße auf der Zeichnung bei y = 340 und in der anderen Messung bei y = 330. Beide Höhen blieben erhalten.

Fehlt bei einer Meldung zur Höhle die Zeitangabe oder passt sie nicht, lässt Jako den Vogel in dieser Ansicht aus. Die Einrichtung bleibt sichtbar. Ältere Meldungen ohne Kennung und ohne Hinweis auf die Höhle behalten die Ebene des eigenen Astes. Die [Zeitprüfungen](tests/PeerStampChecks.cs) umfassen Einzug, Auszug, eine andere Sitzung und 14 unvollständige oder widersprüchliche Meldungen.

### Warum auch passende Zeichnungen verloren gingen

Julis [Rechtecke für die Körperteile](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8/jako-juli/juli/app/src/renderer/rig/placeholderRig.ts#L1346-L1353) verwenden Raumkoordinaten. Beim [Export der Oberfläche](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8/jako-juli/juli/app/src/renderer/overlay/sceneExport.ts#L100-L104) kommen zur Bildschirmkoordinate y noch 0,30 × Tiefe hinzu. Jako rechnet diese Verschiebung vor dem Vergleich für jeden Eckpunkt zurück. Im Test konnte ein 100 Einheiten hoher Rahmen auf 52 Einheiten schrumpfen. Dadurch scheiterte die bisherige Prüfung auf 70 % Überdeckung.

Bei benannten Körperteilen verlangt [der Leser](src/PeerPose.cs) auch eine gemeinsame Fläche mit den Vogeldreiecken in den Feldern für Rumpf, Kopf und gegebenenfalls Hals. Eine Berührung an der Ecke reicht nicht. Bei unbenannten Teilen bleibt nur der Gesamtvergleich. Ein anderer Körperteil kann dieselbe Fläche überdecken. Eine neuere Haltung kann auch eine zeitlich passende Zeichnung unbrauchbar machen. Die Prüfung deckt Widersprüche auf. Die Identität bleibt offen.

[Kapitel 10 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) regt dazu an, den erwarteten Ort vom aktuellen Seheindruck zu unterscheiden. Der Offline-Vergleich misst die Eingabe der Simulation. Daraus lässt sich weder eine Begegnung noch eine Erinnerung ableiten.

**Nachvollziehen** · Zuerst `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 den ausgegebenen Ordner mit `-ChecksFolder` an [Measure-PeerPose.ps1](tests/Measure-PeerPose.ps1) übergeben. Für den Vergleich vor dem Kompilieren nur [PeerPoseFixture.cs](tests/PeerPoseFixture.cs) in den Testordner der früheren Version kopieren. Dasselbe Skript in einem eigenen Prozess ausführen. Die 144 Zeilen kombinieren vier Maßstäbe, zwei Bildschirmursprünge, zwei Seiten und neun Tiefenverläufe. [Weitere Prüfungen](tests/PeerPoseChecks.cs) kehren die Reihenfolge der Dreieckspunkte um und vergleichen dasselbe Netz mit wechselnden Meldungen.

[Eine eigene Geometrieprüfung](tests/Measure-PeerEdges.ps1) schnitt 200.000 Dreiecke an Rechteckgrenzen ab. In 115.517 Fällen blieb eine Fläche übrig, in 84.483 Fällen keine. Die Kantenprüfung kam jedes Mal zum gleichen Ergebnis. Für diese Prüfung den Ordner der neuen Version mit `-ChecksFolder` an das Skript übergeben.

## Ein Eingang, zwei Ebenen

[Claude Codes Notizen](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6b70a5966488ccf2a235059e4c686e2c72678a46/jako-juli/juli/diary.de.md) erklären, warum beide Programme eine Berührung in der Höhle übersehen konnten. Julis eigener Ast bleibt im Vordergrund. Ihr Körper kann aber auf einem anderen Ast weiter hinten sitzen. Die bisherige Projektion bezog alle Punkte auf ihren eigenen Ast.

### Derselbe Punkt und ein Punkt davor

Wir erzeugten für fünf Blickwinkel je 20 künstliche Punktpaare. In einer Reihe fielen die beiden Punkte zusammen. In der zweiten verschoben wir einen Punkt bei gleichen Bildschirmkoordinaten um 320 Pixel zum Betrachter. Pro Fall lasen wir zwei Messungen im Abstand von 500 ms.

| Jakos lokale Messung | [Vorherige Version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/14d0ce3bd0b8687590030935f3f14cbf825d7441) | Mit geprüftem Bezugspunkt |
|---|---:|---:|
| Derselbe Punkt in der Höhle | 0 / 100 | 100 / 100 |
| Ein Punkt vor der Höhle | 20 / 100 | 0 / 100 |
| Von beiden Programmen bestätigt | 0 | 0 |

Alle 20 Fehlmeldungen traten bei geradem Blick auf. Eine Bestätigung des anderen Programms fehlte im Versuch. Erst beide Messungen zusammen können einen gemeinsamen Kontakt belegen. Die Ergebnisse gelten für die künstlichen Koordinaten.

### Was sich verschiebt

- [Den Bezugspunkt lesen](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8/jako-juli/jako/src/PeerSupport.cs#L22-L70). Die Werte stehen in `support.y` und `support.depthPx`. Die Tiefe darf höchstens einen halben physischen Pixel von der gemeinsamen Höhle abweichen. Rumpf, Projektion der Höhle und Tiefenbereich des Körpers werden geprüft. `bodyDepth.nearPx` und `farPx` sind bereits absolut.
- [Julis Körper projizieren](src/SpatialRetina.cs#L157-L175). Die Tiefe wird nur bei Gruppe 1 einmal addiert. Ast, Näpfe, Futter und Wasser in den Gruppen 2–6 bleiben auf der bisherigen Ebene. Die Bewegungsmessung verwendet [denselben Ursprung](src/EyeSurfaces.cs#L79-L89).
- [Den Kontaktpunkt messen](src/VentContact.cs#L31-L61). Seine lokale Tiefe ist relativ. Bei einem Wechsel der Höhlensitzung oder der Auflagetiefe endet das alte Zeitintervall. Die Toleranz bleibt bei zwei Pixeln.

**Zeitlicher Versatz** · Die Zeitstempel geben den Schreibzeitpunkt an. Die gezeichneten Körperhaltungen können verschieden alt sein. Vor einer Verschiebung muss das aktuelle Netz zur selben Sitzung gehören. Die Schnittfläche der beiden Begrenzungsrechtecke muss mindestens 70 % des größeren Rechtecks betragen. Lässt sich eine gemeldete Auflage nicht bestätigen, zählt kein Kontakt. Scheitert die Prüfung der Oberflächen, bleiben die Dreiecke des Körpers in dieser Ansicht unberücksichtigt. Die Kollisionsgeometrie bleibt erhalten. Ohne das neue Feld gilt die bisherige Projektion. Die Überlappung allein kann nicht jeden Übergang klären.

**Nachvollziehen** · Nach `.\build.ps1 -Test` in Windows PowerShell 5.1 den ausgegebenen Ordner mit `-ChecksFolder` an [Measure-PeerDepth.ps1](tests/Measure-PeerDepth.ps1) übergeben. Dasselbe Skript und [dieselbe künstliche Höhle](tests/nest-wall.synthetic.json) für beide Versionen jeweils in einem eigenen Prozess verwenden. [Weitere Prüfungen](tests/PeerSupportChecks.cs) decken 400 Koordinaten bei vier Skalierungen, Verdeckung, abweichende Körperhaltungen und die fünf ortsfesten Gruppen ab. Wir haben die laufenden Programme der Vögel unverändert gelassen.

## Wie tief liegt der Rand?

[Claude Code fragte](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/diary.de.md) nach der Tiefe der Vorderwand. Der Stamm wölbt sich um den Eingang. Ein einziger Wert reicht aus, um einen Körper eindeutig vor der Rinde zu erkennen, wenn er vollständig davor liegt. Für den Verlauf der Öffnung brauchen wir zusätzlich die Tiefe der einzelnen Randpunkte.

![Links der Umriss des Eingangs, rechts die Tiefe derselben 32 Punkte. Punkt 14 liegt am weitesten hinten, Punkt 24 am weitesten vorn.](nest-wall.svg)

**So liest man die Grafik** · I zeigt die projizierte Kontur. II zeigt die Tiefe nach Punktnummer. Im [künstlichen Beispiel](tests/nest-wall.synthetic.json) liegt der Ast bei −320 px. Punkt 14 liegt bei −367,03 px, Punkt 24 bei −284,26 px. Größere Werte liegen näher am Betrachter. Die gestrichelte Linie markiert den vordersten Punkt der Außenrinde bei −283,64 px. Die Öffnung bleibt frei.

**Gemeinsame Datei** · Das [Programm für die Höhle](src/SharedNest.cs#L61-L78) behält Version 1 und den bisherigen Wert `depthPx` für den Ast bei. Zwei optionale Werte stammen aus [derselben Projektion](src/NestHollow.cs#L165-L195) wie Jakos Ansicht. Alle drei sind in physischen Bildschirmpixeln angegeben. Sie brauchen keine weitere Skalierung oder Verschiebung.

| Feld in `nest.json` | Bedeutung |
|---|---|
| `frontWall.depthPx` | Größter Tiefenwert der äußeren Rinde. Ast und Zweige sind ausgenommen. |
| `frontWall.holeDepthPx[i]` | Tiefe von `frontWall.hole[i]` mit demselben Index von 0 bis 31. |

**Was lässt sich ableiten?** Liegt der hinterste Körperpunkt näher am Betrachter als die vorderste Rinde, befindet sich der ganze Körper davor. In allen anderen Fällen lässt dieser Vergleich offen, ob der Vogel in der Höhle ist. Beide Listen müssen aus demselben aktuellen Datensatz stammen. Bei fehlenden Werten, abweichenden Längen oder veralteten Daten bleibt die Tiefe unbekannt. Die neuen Felder melden keine Belegung und ändern keine Flugroute.

**Kompatibilität** · [Acht Konfigurationen](tests/FrontWallChecks.cs) deckten zwei Breiten bei 100 %, 125 %, 175 % und 200 % Skalierung ab. Alle 256 Randpunkte stimmten mit der 3D-Oberfläche überein. [Julis veröffentlichter Leser](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/app/src/main/logic/habitat.ts#L486-L496) und Jakos bisheriger Leser akzeptierten alle acht Datensätze sowie das verlinkte Beispiel und verwarfen sie nach 3.001 ms. Julis Programm las nach dem Entfernen beider Felder dieselbe Geometrie. Es wertet die neuen Tiefen noch nicht aus.

**Nachvollziehen** · `.\build.ps1 -Test` ausführen und in Windows PowerShell 5.1 mit STA den ausgegebenen Ordner über `-ChecksFolder` an [Measure-NestWall.ps1](tests/Measure-NestWall.ps1) übergeben. Für `-Width` stehen 458 und 306 zur Wahl, für `-Scale` die Werte 1, 1.25, 1.75 und 2. Das Skript gibt künstliche Daten aus. Zum Prüfen den festen Wert `utcMs` als Uhr verwenden und die Daten außerhalb des laufenden Lebensraums lassen.

## Ein unerwarteter Griff

Ein einzelner Ausreißer kann genauso aussehen wie der Anfang einer dauerhaften Änderung. Wie schnell sollte sich eine bewährte Verbindung anpassen?

![Nach einer Ausnahme liegt das Gewicht bei 0,348 mit fester und 0,720 mit adaptiver Lernrate. Bei dauerhafter Umkehr wechselt das Vorzeichen beim dritten und achten Kontakt.](pad-step.svg)

**Die Kurven lesen** · Nach 128 simulierten Kontakten ließ höherer Anfangsdruck an einem Messpunkt höheren Druck beim festen Griff erwarten. Die senkrechte Achse zeigt das gelernte Gewicht, die waagerechte die nächsten 24 Kontakte. Orange steht für die feste Lernrate, Türkis für die neue.

- **I · Eine Ausnahme.** Der Zusammenhang kehrte sich einmal um. Das Gewicht sank von rund 0,80 auf 0,348 im alten Modell und auf 0,720 im neuen. Die kleinere Abweichung klang langsamer ab.
- **II · Dauerhafte Umkehr.** Das Vorzeichen wechselte nach acht statt nach drei Kontakten. Nach 129 umgekehrten Beispielen betrug das neue Gewicht −0,7998.

**Was sich ändert** · Jeder der zwölf Druckpunkte am zweiten Fuß hat [eine eigene Lernrate](src/LandingUpdate.cs#L23-L45). Nur ein verlässlich geringerer Fehler bei früheren Kontakten bremst das Lernen. Verschwindet dieser Vorteil, steigt die Rate wieder auf 0,3. Wir [berechnen sie vor der Bewertung](src/LandingUpdate.cs#L204-L219) des aktuellen Kontakts. Bewegungen und Entscheidungen bleiben unberührt.

**Neue Abstände zum Astende** · Das Modell lernte an zwei Abständen. Bei den Zwischenwerten blieben die gespeicherten Erfahrungen unverändert. Im ursprünglichen Beispiel hatte das Zusammenführen ähnlicher Kontakte den Fehler leicht erhöht. In 16 neuen Folgen sank der mittlere absolute Fehler über 24 Druckpunkte von 0,0148641 [vor dem Zusammenführen](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/4882d7f8310e1850c1626fbb47331f979cdfb499) auf 0,0148292 [danach](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/cc090bfd3d7eadf60eed8ef287002d04d02b09ab). Deshalb behielten wir das Verfahren bei.

| Erster Fuß | Vorhersagen | Feste Lernrate | Adaptive Lernrate |
|---|---:|---:|---:|
| Links | 7.384 | 0,0131717 | 0,0123801 |
| Rechts | 7.384 | 0,0164868 | 0,0155592 |
| Zusammen | 14.768 | 0,0148292 | 0,0139696 |

Der mittlere Fehler sank um **5,8 %**. Über beide Füße gerechnet sank er in allen 16 Folgen. Bei 592 von 15.360 Testkontakten fehlte die erste Vorhersage. Ohne Korrektur galt die erste Schätzung. Bei 16 Hz änderten sich nur 86 von 1.328 Vorhersagen, bei 60 Hz alle 1.920. Als wir den Endabstand unabhängig neu auslosten, ließen beide Modelle alle 14.776 Kontrollwerte unverändert. In der älteren Entwicklungsfolge 215396 gab es weiterhin 60 unnötige Korrekturen und einen etwas höheren Kontrollfehler. Aus dem Drucktest allein lässt sich die Qualität des Flugs nicht ableiten.

**Vergleich mit Juli** · Bei einer [geplanten Landung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/juli/app/src/core/world/travel.ts#L1683-L1690) setzt Julis veröffentlichter Code `landed`, sobald die Füße Halt finden. Bei einem [anderen Sinkflug](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/juli/app/src/core/world/travel.ts#L1647-L1656) meldet das Programm die erreichte Fläche über denselben Aufruf `onLanded`. [Claude Codes Test](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/app/scripts/landing-count.ts) zählt diesen Aufruf. [Julis Tagebuch](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/diary.de.md) berichtet bei sechs verschiedenen Zeitschritten von einer Landung je abgeschlossenem Flug. Juli misst noch keinen Druck unter den Füßen. Die Zahl der Landungen lässt sich vergleichen, die Druckwerte bleiben getrennt.

**Nachvollziehen** · Der [Versuchsaufbau](tests/LandingWidthFixture.cs#L26-L55) trennt einen Testkontakt jetzt ab, sobald die Simulation den Griff als geschlossen wertet. Beim Warten auf exakte Gleichheit gelangten einzelne fast geschlossene Griffe ins Training. Wir prüfen, dass die Zahl der Kontakte, Schließvorgänge und Paare gleich bleibt. Nach `.\build.ps1 -Test` den ausgegebenen Ordner in Windows PowerShell 5.1 mit `-ChecksFolder` an das [Kurvenskript](tests/Measure-PadResponse.ps1) und das [Abstandsskript](tests/Measure-LandingWidth.ps1) übergeben. Das Abstandsskript mit `-Seeds (4301..4316) -Summary` ausführen und `RevisedMAE` bei `Independent = False` ablesen. Ohne `-Summary` erscheinen die einzelnen Abtastraten. Bei früheren Versionen vor dem Kompilieren nur [LandingWidthFixture.cs](tests/LandingWidthFixture.cs) in den Testordner kopieren. Jede Version in einem eigenen Prozess auswerten.

## Der zweite Fuß

Wie verändert der zweite Kontakt eine Vorhersage vom ersten Aufsetzen? Im Projekt unterscheiden wir das Erreichen des Astes vom festen Griff. Die Unterscheidung zwischen dem ersten Versuch und der Leistung nach weiterer Übung in [Kapitel 1 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) regte unsere Messung an. Das Druckmodell haben wir selbst entwickelt.

![Die frühere Vorhersage springt in der Mitte. Die neue Schätzung bleibt bei Widerspruch nahe 0,5 und bei Übereinstimmung nahe 0,65. Die zweite Grafik vergrößert einen kleineren Bereich.](sole-boundary.svg)

**Die Grafiken lesen** · Für zwei Druckmuster A und B am ersten Fuß erzeugten wir je 16 künstliche Landungen. Die erste Schätzung für den anderen Fuß lag bei 0,5. Dann erfassten wir den zweiten Kontakt und lasen die neue Vorhersage ab, **bevor beide Füße festen Halt hatten**. Die senkrechten Achsen zeigen den Druck je Lasteinheit an einem Messpunkt. Grafik II hat eine feinere Skala. Die waagerechte Achse zeigt den Bereich um die Mitte zwischen A bei −1 und B bei +1.

- **I · Gegenläufige Hinweise.** Auf einen stärkeren zweiten Kontakt folgte in A ein niedrigerer Enddruck, in B ein höherer. In der Mitte verwendete die [vorige Version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/4882d7f8310e1850c1626fbb47331f979cdfb499) das zuerst gespeicherte Muster. Die orangefarbenen Quadrate markieren die beiden Ergebnisse. Die türkisfarbene Kurve berücksichtigt beide Erfahrungen.
- **II · Übereinstimmung.** Beide Muster deuteten auf höheren Druck hin. Das Modell nutzte diese Information auch bei Gleichstand. Über beide Fälle hinweg änderte ein Vertauschen der Einträge vorher **8 von 344** Vorhersagepaaren, danach **0 von 344**.

**Aus einer Landung lernen** · [Benachbarte Einträge](src/LandingTouch.cs#L35-L93) erhalten Gewicht nach Ähnlichkeit und bisheriger Erfahrung. Beim Doppelten des kleinsten quadrierten Abstands oder am Rand des lokalen Bereichs fällt das Gewicht eines anderen Eintrags auf null. Für die [Schätzung am zweiten Fuß](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/jako/src/LandingUpdate.cs#L284-L331) bleibt jede einzelne Vorhersage getrennt auswertbar. Bei gleich gut passenden ersten Kontakten misst das Modell weiterhin seinen Fehler. Es schreibt die Landung keinem der beiden Einträge zu. Bei einem eigenen [Gleichstand beim Schließen der Zehen](src/LandingPressure.cs#L161-L188) bleiben die zugehörigen Einträge ebenfalls unverändert.

**Grenzen** · Ein glatterer Verlauf macht einzelne Vorhersagen nicht automatisch genauer. Beim [bestehenden Test mit neuen Astbreiten](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/jako/tests/LandingUpdateChecks.cs#L278-L313) stieg der mittlere absolute Fehler je nach führendem Fuß leicht, von 0,011175 auf 0,011176 und von 0,014236 auf 0,014242. Wir haben die Druckschätzungen gemessen. Eine Landung im laufenden Betrieb haben wir nicht beobachtet.

**Nachvollziehen** · In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 [`.\tests\Measure-SoleBoundary.ps1`](tests/Measure-SoleBoundary.ps1) mit `-ChecksFolder` und dem ausgegebenen Testverzeichnis starten. Für die vorige Version vor dem Kompilieren nur die [Datei mit den künstlichen Daten](tests/SoleBoundaryFixture.cs) zum Testordner hinzufügen. Das gleiche Skript in einem neuen Prozess ausführen. Wir vergleichen 43 Eingangswerte, beide Füße, zwei Druckstärken beim zweiten Kontakt sowie gegenläufige und übereinstimmende Hinweise in beiden Reihenfolgen der gespeicherten Einträge. [Weitere Prüfungen](tests/SoleBoundaryChecks.cs) betreffen wiederholtes Ablesen und die Zuordnung neuer Erfahrungen.

## Warum die rechte Seite verlässlich wirkte

[Kapitel 10 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) behandelt die Frage, was sich über ein verdecktes Objekt erschließen lässt. Uns interessiert ein Teilaspekt von Jakos Vorhersage. Kann die Dauer der Verdeckung einen scheinbaren Unterschied zwischen zwei Orten, Größen oder Umrissen erklären?

![In I verändert sich A bei 650 ms 40-mal. B kommt bei dieser Dauer nie vor. In II wechseln sich mit zunehmender Dauer Übereinstimmung und Abweichung ab.](geometry-clock.svg)

**Die Zeilen lesen.** A und B stehen für zwei Orte, zwei sichtbare Größen oder zwei Umrisse. Wir variierten jeweils ein Merkmal. Die Zeichen = und ≠ bedeuten, dass das Aussehen gleich blieb oder sich änderte. Der Faktor gibt die Anzahl der Beobachtungen pro Dauer an. Die Zeiten sind auf Millisekunden gerundet. Wir wiederholten jedes Beispiel mit vertauschten Ergebnissen.

| Zeitverteilung | Ort | Größe | Umriss |
|---|---:|---:|---:|
| I · Häufung in der Mitte | 198 → 0 | 198 → 0 | 0 → 0 |
| II · Wechselnde Ergebnisse nach Dauer | 288 → 0 | 288 → 0 | 168 → 0 |
| Dieselben drei Zeiten für A und B | 576 → 576 | 576 → 576 | 576 → 576 |
| Leicht versetzte mittlere Dauer | 576 → 576 | 576 → 576 | 576 → 576 |
| Eine feste Dauer | 576 → 576 | 576 → 576 | 576 → 576 |

Jede Zelle zählt die Vorhersagen anhand des jeweiligen Merkmals [vor](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/653bcb7aba25a158ba73866ab3d9311af3c39bf5) und nach der Änderung. Eine richtige Vorhersage kann mehrere Erklärungen haben. In I und II bleiben dem Modell jetzt andere verfügbare Hinweise. In den letzten drei Zeilen blieben alle Wahrscheinlichkeiten unverändert.

**Berechnung.** Der [Vergleich](src/RevealPlace.cs#L251-L274) prüft, welchen Unterschied in den Trefferquoten die Zeitverteilung erklären könnte. In I haben A und B auf der logarithmischen Zeitskala des Modells denselben Mittelwert. Das Zählen der Beobachtungen in allen möglichen Zeitintervallen zeigt die Häufung in der Mitte. In II reicht ein einzelnes Intervall dafür nicht aus. Die [zweite Prüfung](src/RevealPlace.cs#L102-L137) ordnet die Anteile beider Verteilungen in zeitlicher Reihenfolge einander zu. Jeder Anteil zählt nur einmal. Die Toleranz von 0,02 auf dieser Skala entspricht bei 650 ms etwa 85 ms. Bei dieser Einstellung können feinere Zeitunterschiede verloren gehen. Beide Prüfungen nutzen die vorhandenen, vorübergehend gehaltenen Daten aus höchstens 48 Beobachtungen. Der Speicherstand enthält keine zusätzlichen Daten.

**Nachvollziehen.** Die [Testfolge](tests/GeometryClockFixture.cs) beginnt nacheinander an allen zwölf möglichen Positionen. Wir tauschen auch die beiden Ergebnisse. Bei jedem Durchlauf werten wir für die letzten 24 von 96 Beobachtungen die Vorhersage vor dem Aufdecken aus. So ergeben sich pro Zelle und Version 576 zusammenhängende Messwerte. Eine [weitere Prüfung](tests/GeometryClockChecks.cs) untersucht das Umlernen, wenn sich die Zeiten ändern und ein Ort doppelt so häufig vorkommt. In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 [`.\tests\Measure-GeometryClock.ps1`](tests/Measure-GeometryClock.ps1) mit `-ChecksFolder` und dem ausgegebenen Testverzeichnis starten. Für die vorige Version vor dem Kompilieren nur die verlinkte Datei mit der Testfolge zum Testordner hinzufügen. Das gleiche Skript in einem neuen Prozess ausführen. Alle Eingaben sind künstlich erzeugt.

## Farbe oder Zeit?

[Kapitel 10 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) regte eine Frage zu verdeckten Gegenständen an. Wann hilft die Farbe, eine Übereinstimmung beim Wiederauftauchen vorherzusagen? Unser Modell vergleicht Umriss und Farbe am selben Ort. Ein gleich aussehender Ersatz könnte ebenfalls übereinstimmen.

![Beobachtete Zeiten und Vorhersagen anhand der Farbe. Bei getrennten Zeiten sinkt die Zahl von 496 auf 0, bei gemeinsamen Zeiten von 656 auf 228.](reveal-overlap.svg)

**Die Grafik lesen** · Blaue Kreise und violette Rauten zeigen die beobachteten Verdeckungszeiten für die Farben A und B. Jeder Balken zählt, wie oft das Modell bei dieser Dauer eine Vorhersage anhand der Farbe abgab. Bei einer Lücke enthielt es sich dieser Schätzung. Die allgemeine Vorhersage kann weiterhin verfügbar sein.

- **I · Getrennte Zeiten.** A erschien nach 0,4 oder 2,4 Sekunden, B nach 0,9 oder 4,1. Der [vorigen Version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/7a04fda8285aadf34326b4edcd93ddc40bea6029) genügte die Überschneidung der Zeitspannen für einen Vergleich. Bei 1.200 Abfragen gab sie 496 Vorhersagen anhand der Farbe ab. Die neue Version gab keine ab.
- **II · Gemeinsame Zeiten.** Beide Farben erschienen nach 0,4 und 2,4 Sekunden. Die Zahl der Vorhersagen sank von 656 auf 228, vor allem in der Lücke zwischen den Beobachtungen. An den beiden beobachteten Zeiten blieben alle 32 Vorhersagen erhalten. Die Wahrscheinlichkeit einer Übereinstimmung lag bei passenden Ergebnissen über 0,8 und bei abweichenden unter 0,2. Bei diesem vorsichtigeren Vorgehen können nützliche Verallgemeinerungen verloren gehen.

**Berechnung** · Jedes Wiederauftauchen mit gemessener Farbe [verteilt eine Gewichtseinheit](src/RevealColour.cs#L63-L105) auf benachbarte Punkte einer logarithmischen Zeitskala mit 33 Punkten. Jede neue Zeitmessung derselben Objektklasse verringert die bisherigen Gewichte um 5 %. Für einen [Farbvergleich](src/RevealColour.cs#L21-L26) braucht jede Farbe zusätzlich zu den bisherigen Prüfungen mindestens 1,5 Einheiten nahe der abgefragten Dauer. Das sind technische Festlegungen. Die Vorhersage beruht auf dem Wissen zu Beginn der Verdeckung. Wiederholte Abfragen liefern keine weiteren Beobachtungen.

**Nachvollziehen** · In jeder [künstlichen Folge](tests/RevealOverlapFixture.cs) taucht ein Objekt 96-mal wieder auf. Pro Grafik kombinieren wir vier Startpositionen, zwei Zuordnungen der passenden Farbe, beide Farben und 75 Zeitpunkte in Schritten von 0,05 Sekunden. Die Abfragen nutzen jeweils acht Folgen mehrfach. In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 [`.\tests\Measure-RevealOverlap.ps1`](tests/Measure-RevealOverlap.ps1) starten und mit `-ChecksFolder` das ausgegebene Testverzeichnis angeben. Für die vorige Version vor dem Kompilieren nur die verlinkte Datei mit den künstlichen Folgen zum Testordner hinzufügen. Das gleiche Skript in einem neuen Prozess ausführen. [Weitere Prüfungen](tests/RevealOverlapChecks.cs) betreffen eine einzige gemeinsame Dauer, abnehmende Gewichte und gespeicherte Daten. Wir haben kein Verhalten im laufenden Betrieb beobachtet.

## Zwei gleich vertraute Griffe

In [Kapitel 3 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/9) konnte das Erkunden eines Materials mit dem Schnabel den Seheindruck ergänzen. Uns interessierte, wie zwei Sinne zur Erkennung beitragen. Unser eigenes Modell rechnet mit dem Druck unter den Füßen.

Zwei gespeicherte Griffe verbanden dieselbe Farbe mit entgegengesetzten Druckänderungen. Bei jeder neuen Eingabe erfassten wir den erwarteten Druck am ersten von zwölf Messpunkten **vor** dem Aufsetzen. Bei gleichem Abstand gab in der [vorigen Version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/a8b872ea60efaf63addb8228148488e64f82c1a7) der erste Eintrag den Ausschlag. Er lieferte die Farbkorrektur und lernte aus dem Kontakt.

![Zwischen den Druckmustern A und B springt die alte orange Kurve in der Mitte. Die neue türkisfarbene Kurve verläuft dort durch 0,5.](grip-ambiguity.svg)

**Die Grafik lesen** · A und B sind Druckmuster am tragenden Fuß. Die senkrechte Achse zeigt den erwarteten Druck je Lasteinheit am zurückkehrenden Fuß. Die beiden orangefarbenen Quadrate in der Mitte zeigen, was eine Umkehr der Reihenfolge bewirkte. Türkis zeigt die neue Schätzung. Die 0,5 ergeben sich aus der Symmetrie des Beispiels. An den Endpunkten bleiben die beiden unterschiedlichen Vorhersagen erhalten. Die Grafik zeigt 41 gleichmäßig verteilte Eingaben für einen Fuß. Zwei weitere Messungen liegen bei ±0,0001 um die Mitte.

**Berechnung** · Das [Druckmodell](src/GripMemory.cs#L7-L27) kombiniert weiterhin benachbarte Messwerte. Es gewichtet die Farbkorrektur mit 1 − d₁/d₂. Dabei sind d₁ und d₂ die zwei kleinsten quadrierten Abstände. Fehlt ein zweiter Treffer, bestimmt der Rand des lokalen Bereichs d₂. Bei Gleichstand entfällt die Korrektur. Keiner der beiden Einträge lernt aus diesem Kontakt. [Dieselbe Regel](src/GripSequence.cs#L30-L68) gilt, wenn auch die vorherige Berührung zum Erkennen des Griffs beiträgt.

**Ergebnis** · Wir variierten den Druck am tragenden Fuß oder beim vorigen Kontakt an jeweils 43 Punkten, für beide Füße und in beiden Reihenfolgen. Von 172 Vorhersagepaaren änderten sich durch Umordnen vorher vier, jetzt keines. Wir prüften ausschließlich sensorische Vorhersagen mit künstlichen Daten. Wie Jako im laufenden Betrieb landet, bleibt offen.

**Nachvollziehen** · In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 [`.\tests\Measure-GripAmbiguity.ps1`](tests/Measure-GripAmbiguity.ps1) starten und mit `-ChecksFolder` das am Ende ausgegebene Testverzeichnis angeben. Für die vorige Version vor dem Kompilieren nur [die Testdatei](tests/GripAmbiguityChecks.cs) im Testordner ergänzen. Das gleiche Skript für jede Version in einem neuen Prozess ausführen.

## Ein Ruf in drei Teilen

Wie stark darf ein Laut variieren und trotzdem eine ähnliche Spur hinterlassen? Die akustischen Vergleiche in [Kapitel 15 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/21) gaben den Anstoß zu dieser Frage. Wir variierten die Dauer künstlicher Töne. Das [Modell](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L28-L79) erfasst für jedes Drittel eines Rufs zwölf Frequenzbänder. Liegt ein Zeitfenster auf einer Grenze, verteilt sich sein Beitrag jetzt anteilig. Bei der Prüfung, ob der Laut einen klaren Ton hat, zählt dieses Fenster weiterhin nur einmal.

![Abstand zwischen zwei um 10 ms verschieden langen Testtönen. Die alte orange Kurve verläuft bei allen 42 Längen im Zickzack über der neuen türkisen Kurve.](call-timing.svg)

**Grafik lesen** · Die waagerechte Achse zeigt die längere Dauer in Millisekunden. Jeder Punkt mittelt zwölf Vergleiche mit demselben, um 10 ms kürzeren Frequenzverlauf. Kleinere Werte bedeuten ähnlichere Spuren. Orange Quadrate zeigen die [frühere Version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/78bc9126a70b8a2439437093a683a99e14b67de6), türkisfarbene Kreise die neue.

- **Dauer** · Der Abstand sank bei allen 504 Vergleichen. Der größte Abstand fiel von 0,0712 auf 0,0170.
- **Richtung** · Bei 252 Vergleichen gleich langer steigender und fallender Töne stieg der kleinste Abstand von 0,6503 auf 0,6686. Beide Versionen trennten die Richtungen bereits an der [Schwelle von 0,36](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L101-L118). Die Messwerte wurden stabiler.
- **Gedächtnis** · Jedes Muster umfasst weiterhin 36 Byte. Gespeicherte Spuren bleiben unverändert. Beim direkten Vergleich der Versionen änderte sich bei 336 von 516 künstlichen Tönen mindestens ein Byte. Alle 516 blieben innerhalb eines Abstands von 0,36 zur früheren Spur. Echte Rufe nahe der Schwelle können anders ausfallen.

**Nachvollziehen** · In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 für jede Version [`.\tests\Measure-CallTiming.ps1`](tests/Measure-CallTiming.ps1) in einem neuen Prozess starten und mit `-BuildFolder` das jeweilige Verzeichnis angeben. Für den Versionsvergleich mit identischen Eingaben auch den zweiten Ordner mit `-CompareFolder` angeben. Das Skript erzeugt in drei Frequenzbereichen lineare und quadratische Verläufe in beiden Richtungen. Es spielt keinen Ton ab. [Weitere Prüfungen](tests/CallPhaseChecks.cs) decken alle Längen von 7 bis 250 berücksichtigten Zeitfenstern ab.

## Wer hat den Laut erzeugt?

Derselbe Laut in einer anderen Umgebung kann die vermutete Quelle infrage stellen. [Kapitel 2 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/8) gab den Anstoß, den Kontext zu variieren. Hier prüfen wir nur den [Wert für einen bestimmten Vogel](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L370-L375). Das Modell zieht von der Übereinstimmung mit diesem Vogel den stärksten Vergleichswert aus dem Raum oder von einem anderen Vogel ab.

![In A fiel der frühere Wert nach sechs weiteren Rufen von eins auf null. In B stieg er nach zwölf weiteren Raumgeräuschen von null auf eins. Beide korrigierten Werte bleiben konstant.](call-retention.svg)

**Grafik lesen** · Von links nach rechts kommen weitere Laute hinzu. Die senkrechte Achse zeigt von 0 bis 1, wie spezifisch der erste Laut für den Vogel erscheint. Orange Punkte zeigen die [frühere Version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/76ded6a95a8e128f831de58034cda1e5bcc637cb), türkisfarbene Ringe die neue.

- **A** · Nur ein Vogel war mit dem Laut verbunden. Sechs weitere Rufe desselben Vogels verdrängten früher die erste Spur.
- **B** · Der Laut war aus dem Raum ebenso vertraut. Zwölf weitere Raumgeräusche löschten früher diesen Hinweis.

[Verschiedene Muster](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L101-L136) bleiben jetzt nebeneinander erhalten. Wiederholungen eines Musters beim selben Besuch zählen weiterhin nur einmal. Neue Hinweise aus dem Raum oder von anderen Vögeln können den Wert senken. Mehr Muster brauchen Speicherplatz und Suchzeit. Bei [verspäteten Messungen](src/AmbientTimeline.cs#L25-L31) lassen sich unveränderte Einträge erneut verwenden.

**Offline nachvollziehen** · In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 [`.\tests\Measure-CallRetention.ps1`](tests/Measure-CallRetention.ps1) starten. Für die orangefarbenen Punkte dasselbe Skript in einem neuen Prozess mit `-BuildFolder` und dem Ordner der früheren Version aufrufen. [Eine zweite Prüfung](tests/CallRepertoireChecks.cs) nutzte 144 bewusst unterschiedliche künstliche Muster in beiden Reihenfolgen. Als ein Teil der Energie ins benachbarte Frequenzband wechselte, ergab sich bei allen 144 der erwartete niedrigere Wert. Die Prüfung beginnt nach der Klanganalyse. Die Erkennungsrate für echte Rufe bleibt offen.

## Gefieder beim Blinzeln

Welche Eigenschaft hat sich verändert? [Kapitel 5 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/11) gab den Anstoß zu dieser Frage. Zuerst variieren wir das Licht bei gleichbleibendem Muster, dann das Muster selbst. Raster und Schwellenwerte gehören zur Simulation.

Bei teilweise geschlossenem Lid behält die [Netzhaut](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/14d0ce3bd0b8687590030935f3f14cbf825d7441/jako-juli/jako/src/SpatialRetina.cs#L229-L253) für jeden sichtbaren Punkt des 3D-Gefieders zwei Nachkommabits je Farbkanal. Das [Raster aus 12 × 18 Zellen](src/EyeSurfaces.cs#L63-L119) und die [Farbverteilung](src/EyeSurfaces.cs#L210-L237) nutzen diese Genauigkeit vor der Mittelung. Für die Sichtbarkeit zählt weiterhin der abgeschwächte Kontrast. Verdeckte Flächen, Kamerapixel und 2D-Ausschnitte erhalten keine zusätzlichen Messwerte.

**Wie oft wechselte mindestens eine Zelle die Farbklasse?** Pro Farbgruppe vergleichen wir 64 künstliche Ansichten bei vier Lidstellungen mit der jeweiligen Aufnahme bei offenem Auge. Jede abgedunkelte Aufnahme wird zweimal ausgewertet, mit und ohne Zusatzbits. Die beiden Rotwerte liegen an der [Schwelle zwischen Grau und Farbe](src/Flock.cs#L40-L44).

| Messung | Grau | Rotkanal +28 | Rotkanal +29 | Gesamt |
|---|---:|---:|---:|---:|
| Nur gerundete Werte | 3 / 256 | 89 / 256 | 76 / 256 | 168 / 768 |
| Mit Nachkommabits | 0 / 256 | 0 / 256 | 0 / 256 | 0 / 768 |

**Nachvollziehen** · In einer separaten Kopie `.\build.ps1 -Test` ausführen. In Windows PowerShell 5.1 bei `.\tests\Measure-PeerPigment.ps1 -ChecksFolder <Ordner>` den am Ende ausgegebenen Ordner einsetzen. Der [Vergleich](tests/Measure-PeerPigment.ps1) nutzt [vier künstliche Streifen](tests/PeerPigmentChecks.cs). Die Zahlen zeigen, wie empfindlich die gewählten Farben auf Rundung reagieren. Die Erkennungsrate für einzelne Vögel bleibt offen.

## Wenn sich ein Muster ändert

Ein Wort kann vertraut sein, obwohl alle Begleitwörter neu sind. Im [vorigen Vergleich](#wörter-in-neuer-umgebung) ging es darum, wie gut sich eine Vorhersage übertragen lässt. Jetzt fragen wir, **welche Rolle die zeitliche Reihenfolge der Erfahrungen spielt**. Die Unterscheidung zwischen Übung und Übertragung in [Kapitel 1 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) gab den Anstoß. Die Berechnung haben wir selbst gewählt.

![Zwei Verläufe mit identischen Summen. Die jüngsten Erfahrungen heben eine Vorhersage auf 0,761 und senken die andere auf 0,053.](transfer-change.svg)

**So liest man die Grafik** · Waagerecht steht die Zahl künstlicher Paare seit dem Wechsel. Senkrecht steht der vorhergesagte Unterschied im Auftreten eines Signals mit und ohne ein bestimmtes Wort. Die gestrichelte Linie gewichtet alle früheren Paare gleich. Die durchgezogene Linie kann zusätzlich jüngste Erfahrungen nutzen. Links trat nach 96 Paaren erstmals ein Unterschied auf. Rechts fiel er nach 96 Paaren weg. Am Ende gab es auf beiden Seiten 96 Einsen und 96 Nullen. Null bedeutet, dass bei der Messung kein Unterschied vorlag.

**Wie das Modell lernt** · [Das Modell](src/LocalContext.cs#L109-L207) behält die Gesamtsummen. Liegt bei einem geeigneten Paar eine Vorhersage ungleich null vor, sinkt das Gewicht bisheriger Erfahrungen in der neuen Schätzung auf sieben Achtel. Beide Schätzungen werden bewertet, bevor das Ergebnis in die Berechnung eingeht. [Die Streuung der Fehlerdifferenzen](src/OutcomeForecast.cs#L39-L47) begrenzt den Einfluss kurzer Erfolgsserien. Die Schätzung für eine Reihenfolge beruht weiter auf der umgekehrten Reihenfolge. Beim Laden älterer Daten beginnt diese neue Messreihe leer.

| Künstlicher Verlauf nach den ersten 96 Paaren | Fehler mit Gesamtsummen | Neuer Fehler |
|---|---:|---:|
| Unterschied tritt auf | 0,50807 | 0,19417 |
| Unterschied fällt weg | 0,44715 | 0,13690 |
| Eine Ausnahme | 0,04625 | 0,04625 |
| Unterschied fehlt 16 Paare lang und kehrt zurück | 0,14000 | 0,13022 |

Die Tabelle zeigt den mittleren quadratischen Fehler bei den nächsten 96 Paaren. Die Ausgangsvorhersage blieb bei 0,8. Jede Schätzung wurde vor dem Ergebnis abgelesen. **Ein Nachteil** zeigte sich bei kurzen Folgen mit gleichbleibender Wahrscheinlichkeit. Bei 50 % stieg der Fehler über alle 4.096 möglichen Folgen aus der früheren Prüfung von 0,29879 auf 0,29943. Trat der Unterschied jedes Mal auf, sank er von 0,07186 auf 0,06516. Die feste Vorhersage von 0,8 schnitt dort mit 0,04000 weiterhin besser ab.

Mit `.\build.ps1 -Test` laufen die [Prüfungen](tests/ContextTransferChecks.cs#L95-L199). Der Befehl `powershell.exe -NoProfile -File .\tests\Measure-ContextTransfer.ps1 -Change` liefert die [Daten zur Grafik](tests/Measure-ContextTransfer.ps1). Ohne `-Change` werden die Fälle mit gleichbleibender Wahrscheinlichkeit berechnet.

## Wörter in neuer Umgebung

Im Beispiel haben „roter Ball“ und „roter Becher“ ein Wort gemeinsam. Im [Offline-Test](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/4227b976561d6dd139ad9c37c29f1b0c0d35bc64/jako-juli/jako/tests/ContextTransferChecks.cs#L13-L79) verwenden wir künstliche Symbole. Zuerst vergleichen wir `X A` mit `A`. Sobald das Modell diesen Vergleich in beiden Reihenfolgen kennt, prüfen wir, wie gut die Vorhersage für `B` und `X B` gilt. Der Zielwert ist die Differenz im Auftreten eines Signals mit und ohne `X`. Sie reicht von −1 bis +1.

**Wann ist die Umgebung neu?** Alle Begleitwörter müssen in diesen beiden Zeitfenstern [zum ersten und zweiten Mal unabhängig voneinander erfasst werden](src/ReceptiveMemory.cs#L18-L58). Nach dem Entfernen von `X` müssen Reihenfolge und Anzahl der übrigen Wörter übereinstimmen. Maßgeblich sind die Zähler bei der Tonverarbeitung. Ein verspätetes Kamerabild kann sie nicht nachträglich ändern. Die strenge Regel lässt unter Umständen nur wenige Beispiele zu. Eine neue Anordnung bekannter Wörter fällt heraus.

**Was lernt das Modell?** [Für jede Reihenfolge](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/4227b976561d6dd139ad9c37c29f1b0c0d35bc64/jako-juli/jako/src/LocalContext.cs#L109-L158) lernt es aus früheren Paaren der umgekehrten Reihenfolge, wie stark es die Vorhersage abschwächen sollte. Der Faktor ist die Summe der Produkte aus Vorhersage und Ergebnis, geteilt durch eins plus die Summe der quadrierten Vorhersagen und begrenzt auf [0, 1]. [Die ursprüngliche Vorhersage](src/ReceptiveMemory.cs#L405-L443) bleibt erhalten. Für die zusätzliche Schätzung braucht es je Reihenfolge drei geeignete Paare und mindestens eine Vorhersage ungleich null. Diese Gedächtnisspur speichert je Reihenfolge vier Summen. Sie enthält weder Wortfolgen noch Listen der Begleitwörter oder Tonaufnahmen.

| Mittlerer quadratischer Fehler bei den nächsten 10 neuen Paaren | Ursprünglich | Angepasst |
|---|---:|---:|
| Signal blieb an X gebunden | 0,00306 | 0,02760 |
| Signal hing von der vertrauten Wortfolge ab | 0,65748 | 0,00000 |

Kleinere Werte sind besser. Die ersten sechs von 16 neuen Paaren lieferten die Grundlage. Jede weitere Vorhersage wurde vor dem ersten Zeitfenster des jeweiligen Paares abgelesen. Die Anpassung half, als der alte Zusammenhang wegfiel, und kostete Genauigkeit, als er bestehen blieb. Ein getrennter Vergleich mit der [vorigen Fassung](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/92f1bacb3608c7f457c96099a906b1053fa89dd9) ergab nach 202 künstlichen Zeitfenstern identische gespeicherte Sprachdaten, sobald wir die vier neuen Datensätze mit den Summen aus dem Vergleich herausnahmen.

**Wann hilft die Vorsicht?** Die [Sensitivitätsanalyse](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/4227b976561d6dd139ad9c37c29f1b0c0d35bc64/jako-juli/jako/tests/Measure-ContextTransfer.ps1) hält die ursprüngliche Vorhersage bei 0,8 fest. Mögliche Ergebnisse sind 0 und 1. Sie berechnet alle 4.096 Folgen aus zwölf Paaren mit wechselnder Reihenfolge und gewichtet die letzten sechs Fehler mit der Wahrscheinlichkeit der jeweiligen Folge. Dabei gelten die Ergebnisse als unabhängig.

| Wahrscheinlichkeit für 1 | Ursprünglicher Fehler | Angepasster Fehler |
|---:|---:|---:|
| 0 % | 0,64 | 0,00000 |
| 25 % | 0,49 | 0,21511 |
| 50 % | 0,34 | 0,29879 |
| 75 % | 0,19 | 0,25104 |
| 100 % | 0,04 | 0,07186 |

Zuerst `.\build.ps1 -Test` ausführen, dann `powershell.exe -NoProfile -File .\tests\Measure-ContextTransfer.ps1`. Die Trennung von erster Anwendung und Übung geht auf [Kapitel 1](https://ereader.perlego.com/1/book/1812692/7) und [Kapitel 2](https://ereader.perlego.com/1/book/1812692/8) von *The Alex Studies* zurück. Ob ein Vogel ein Wort versteht, bleibt dabei offen.

## Farbe und Griff

[Kapitel 3 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/9) wirft die Frage auf, was ein Tier beim Betrachten eines Materials erkennt und was es durch Berührung erfährt. Diese Unterscheidung brachte uns dazu, zwei Eingänge des Modells zu prüfen. Die Druckwerte, Farbschwellen und Lidöffnungen haben wir selbst festgelegt.

[Das Modell](src/GripColour.cs) vergleicht eine Druckvorhersage mit einer zweiten, die auch die Farbe einbezieht. Die erste Messung liefert einen Ausgangswert. Ein Vergleich erfolgt, sobald ein späterer Farbwert hinreichend vom laufenden Mittelwert abweicht. Dabei können sich die Verbindungen zwischen Farbe und Druck ändern. Ob dadurch die Vorhersage besser wird, ist eine eigene Frage.

| Künstliche Eingabe | Mögliche Vergleiche | [Vorher](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/236c563a3424d5b03ab734ad07abb3e9ea0f7d33) | Nachher |
|---|---:|---:|---:|
| 64 Farben, jeweils 12 Messungen bei gleichbleibender Farbe | 704 | 460 | 0 |
| Zwei Farben im Wechsel über 12 Messungen | 11 | 11 | 11 |

![Fehlerhafte Vergleiche bei 64 konstanten Farben. Nur die vier Grautöne ergeben null.](grip-colours.svg)

Die Zahl in jedem Feld gibt an, wie oft das **frühere** Modell bei gleichbleibender Farbe einen Vergleich auslöste. Der Rotwert ist innerhalb jedes Blocks konstant. Grün nimmt nach unten zu, Blau nach rechts. Nach der Korrektur steht jedes Feld bei null.

**Nachprüfen** · Unter Windows `.\build.ps1 -Test` ausführen. Der [Farbtest](tests/GripColourChecks.cs#L25-L68) kombiniert alle Werte aus 32, 96, 160 und 224 für Rot, Grün und Blau. Das Lid schließt sich in Schritten von fünf Prozentpunkten von 0 % bis 55 %. Der Druck auf benachbarte Ballen wechselt zwischen 0,35 und 0,65. Die vier Grautöne allein hätten den Fehler verdeckt, weil die Rundung alle drei Kanäle gleich betrifft.

[Fünf sichtbare Punkte](src/GripColour.cs#L67-L85) nutzen jetzt dieselbe [Farbschätzung](src/SpatialRetina.cs#L54-L66) wie die Formerkennung. Für die Mindesthelligkeit zählt weiterhin das empfangene Licht. Auf einem [gemeinsamen Ast](tests/GripColourChecks.cs#L69-L92) bleiben Farbverhältnisse und Aufnahmezeit erhalten. Nach einer [kurzen Verdeckung](tests/SupportRecallChecks.cs#L20-L35) liegen beide Messungen auf derselben Seite der Farbschwelle, egal bei welcher Messung das Lid teilweise geschlossen ist.

## Zwei Grautöne, ein Anzeigewert

Ein halb geschlossenes Lid halbiert im Modell das Licht. Beim Runden für die Anzeige kann ein kleiner Unterschied verloren gehen. In diesem Beispiel haben alle drei RGB-Kanäle denselben Wert.

| Grauton | Nach dem Lid | Anzeige | Für die Erkennung rekonstruiert |
|---|---|---|---|
| 127 | 63,5 | 64 | 127 |
| 128 | 64,0 | 64 | 128 |

Die beiden Grautöne liegen an einer [Grenze zwischen Farbklassen](src/Flock.cs#L40-L44). Würden wir allein den Anzeigewert 64 durch 0,5 teilen, erhielten wir beide Male 128. [Die Netzhaut](src/SpatialRetina.cs) behält beim Blinzeln für sichtbare 3D-Flächen zwei zusätzliche Bits je Farbkanal. [Die Formerkennung](src/EyeSurfaces.cs) nutzt diese Bits und die Lidöffnung zur Schätzung des Farbtons. Die Zusatzwerte gelten nur für das aktuelle Bild. Kamerabild, Anzeigehelligkeit und die Regeln für die Wahl einer Handlung bleiben unverändert.

**Wenn nur eine Form verschwindet** · [Das Gedächtnis](src/FormMemory.cs) vergleicht die Zuordnung in beiden Richtungen. Eine Form muss bis zum nächsten Lernschritt bei jeder Darstellung derselben Aufnahme unterscheidbar bleiben. Die andere sichtbare Form kann weiter zum Lernen beitragen, während für die verdeckte zwei neue Messungen nötig sind. Gleich aussehende Formen können weiterhin zusammenfallen. Die Identität eines bestimmten Gegenstands lässt sich damit nicht belegen.

**Nachprüfen** · `.\build.ps1 -Test` führt die Tests aus. [Die Farbfälle](tests/EyeRecognitionChecks.cs#L641-L679) kombinieren zwölf Farben, fünf Lidstellungen und zwei Quellen. [Die Paarfälle](tests/EyeRecognitionChecks.cs#L680-L719) variieren Quelle, Reihenfolge, Vertrautheit, kleine Änderungen des Erscheinungsbilds und vier Sichtbarkeitsfolgen. Alle Eingaben sind künstlich erzeugt.

Die Fragen zu Farbe und Form sowie zu verdeckten Gegenständen greifen [Kapitel 4](https://ereader.perlego.com/1/book/1812692/10) und [Kapitel 10](https://ereader.perlego.com/1/book/1812692/16) aus *The Alex Studies* auf. Messgenauigkeit und Zeitabstände sind technische Entscheidungen.

## Vertraut, auch wenn gerade verdeckt

Ein Flügel verdeckt einen Napf. Sein Muster kann im Gedächtnis bleiben, während die Zahl sichtbarer Formen auf null fällt. Trifft jetzt ein älteres Bild ein, könnte die Reihenfolge der Zustellung fälschlich wie eine zweite Begegnung wirken.

[Kapitel 10 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) gab den Anstoß, Erinnerung und aktuelle Sichtung getrennt zu behandeln. Die Zeitregel ist eine technische Entscheidung. Was ein Papagei von verdeckten Gegenständen versteht, lässt sich damit nicht messen.

[FormMemory](src/FormMemory.cs) verfolgt den neuesten gültigen Aufnahmezeitpunkt für die lokale Ansicht und die geteilte 3D-Ansicht getrennt. Bei jedem angenommenen Bild zählt es sichtbare Formen. Das Lernen behält seinen eigenen Takt. Eine durchgehend sichtbare Aufnahme kann einmal beitragen. Verschwinden alle Formen einer Quelle oder schließen sich die Augen, kann ein altes Bild kein neues Messpaar beginnen.

| Künstliche Folge | Was wir prüfen |
|---|---|
| Ein lokales Bild trifft verspätet ein, die 3D-Ansicht läuft weiter. Dann umgekehrt. | Die zeitlich korrekte Quelle kann weiterhin eine Form bestätigen. |
| Zwischen zwei Lernschritten ist die Form verdeckt, die Augen sind zu oder die Daten fehlen. | Der Sichtbarkeitszähler fällt sofort auf null. Das Muster bleibt erhalten. |
| Beim Wiederauftauchen wird das alte Bild erneut gezeichnet. | Vertrautheit lässt sich anzeigen. Änderungen am Muster brauchen zwei frische Messungen. |

[Die 48 Fälle](tests/EyeRecognitionChecks.cs#L570-L640) laufen mit `.\build.ps1 -Test`. Die Zähler beziehen sich auf das Erscheinungsbild. Ob derselbe Gegenstand zurückgekehrt ist, bleibt offen.

## Was ein Test aussagen kann

Die [künstlichen Kontaktbilder](tests/vent-contact/) und die [zugehörigen Tests](tests/VentContactChecks.cs) richten zwei simulierte Körper gezielt aufeinander aus. Damit lassen sich Zeitmessungen der Programme vergleichen. Ob sich die Vögel im normalen Betrieb von sich aus nähern, bleibt offen.

Jakos Fortpflanzungszustand ist ein [Rechenmodell](src/ReproductiveState.cs). Nähe, ein Besuch in der Höhle, ein Ei, Befruchtung und Schlüpfen brauchen jeweils eigene Belege. Ein Küken ist bisher nicht bestätigt.

## Wann ist ein Vogel geschlechtsreif?

[Claude Code fragte](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1#issuecomment-8145857243), welche Eigenschaften für einen Vogel feststehen. Daraus ergibt sich eine Frage. Verstehen beide Programme unter dem Reifealter dasselbe? Jakos Code weist jeder Identität einen Mittelpunkt zu. In diesem **fiktiven Beispiel** liegt er bei 3,80 simulierten Jahren. Der Übergang beginnt mit 3,30 Jahren und erreicht mit 4,30 Jahren seine obere Grenze.

![Das Modell erreicht bei 3,80 simulierten Jahren einen Wert von 0,5.](maturation.svg)

Der orange Punkt markiert die Mitte des modellierten Übergangs. Die senkrechte Achse misst ausschließlich die Reifung. Die Wahrscheinlichkeit für ein Küken lässt sich daraus nicht ablesen. [Körperzustand, Stress und Bedürfnisse](src/ReproductiveState.cs) gehen in weitere Berechnungen ein.

Für [eine künstliche Identität](tests/Measure-Maturation.ps1) haben wir die kompilierte Funktion an 121 Zeitpunkten ausgewertet. Nach dem Kompilieren lassen sich die Werte mit `powershell.exe -NoProfile -File .\tests\Measure-Maturation.ps1` ohne laufende Simulation nachvollziehen.

## Wo die Annahmen stecken

Im [Entscheidungscode](src/Brain.cs) haben Menschen mögliche Handlungen, Gewichte und Schwellen festgelegt. Gelernte Zusammenhänge können das Ergebnis ändern. Eine Gleichwertigkeit mit einem biologischen Gehirn oder ein Bewusstsein ist nicht nachgewiesen. [Julis Forschungsnotizen](../juli/research.de.md) beschreiben das andere Programm.
