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

## Wörter in neuer Umgebung

Im Beispiel haben „roter Ball“ und „roter Becher“ ein Wort gemeinsam. Im [Offline-Test](tests/ContextTransferChecks.cs#L13-L79) verwenden wir künstliche Symbole. Zuerst vergleichen wir `X A` mit `A`. Sobald das Modell diesen Vergleich in beiden Reihenfolgen kennt, prüfen wir, wie gut die Vorhersage für `B` und `X B` gilt. Der Zielwert ist die Differenz im Auftreten eines Signals mit und ohne `X`. Sie reicht von −1 bis +1.

**Wann ist die Umgebung neu?** Alle Begleitwörter müssen in diesen beiden Zeitfenstern [zum ersten und zweiten Mal unabhängig voneinander erfasst werden](src/ReceptiveMemory.cs#L18-L58). Nach dem Entfernen von `X` müssen Reihenfolge und Anzahl der übrigen Wörter übereinstimmen. Maßgeblich sind die Zähler bei der Tonverarbeitung. Ein verspätetes Kamerabild kann sie nicht nachträglich ändern. Die strenge Regel lässt unter Umständen nur wenige Beispiele zu. Eine neue Anordnung bekannter Wörter fällt heraus.

**Was lernt das Modell?** [Für jede Reihenfolge](src/LocalContext.cs#L109-L158) lernt es aus früheren Paaren der umgekehrten Reihenfolge, wie stark es die Vorhersage abschwächen sollte. Der Faktor ist die Summe der Produkte aus Vorhersage und Ergebnis, geteilt durch eins plus die Summe der quadrierten Vorhersagen und begrenzt auf [0, 1]. [Die ursprüngliche Vorhersage](src/ReceptiveMemory.cs#L405-L443) bleibt erhalten. Für die zusätzliche Schätzung braucht es je Reihenfolge drei geeignete Paare und mindestens eine Vorhersage ungleich null. Diese Gedächtnisspur speichert je Reihenfolge vier Summen. Sie enthält weder Wortfolgen noch Listen der Begleitwörter oder Tonaufnahmen.

| Mittlerer quadratischer Fehler bei den nächsten 10 neuen Paaren | Ursprünglich | Angepasst |
|---|---:|---:|
| Signal blieb an X gebunden | 0,00306 | 0,02760 |
| Signal hing von der vertrauten Wortfolge ab | 0,65748 | 0,00000 |

Kleinere Werte sind besser. Die ersten sechs von 16 neuen Paaren lieferten die Grundlage. Jede weitere Vorhersage wurde vor dem ersten Zeitfenster des jeweiligen Paares abgelesen. Die Anpassung half, als der alte Zusammenhang wegfiel, und kostete Genauigkeit, als er bestehen blieb. Ein getrennter Vergleich mit der [vorigen Fassung](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/92f1bacb3608c7f457c96099a906b1053fa89dd9) ergab nach 202 künstlichen Zeitfenstern identische gespeicherte Sprachdaten, sobald wir die vier neuen Datensätze mit den Summen aus dem Vergleich herausnahmen.

**Wann hilft die Vorsicht?** Die [Sensitivitätsanalyse](tests/Measure-ContextTransfer.ps1) hält die ursprüngliche Vorhersage bei 0,8 fest. Mögliche Ergebnisse sind 0 und 1. Sie berechnet alle 4.096 Folgen aus zwölf Paaren mit wechselnder Reihenfolge und gewichtet die letzten sechs Fehler mit der Wahrscheinlichkeit der jeweiligen Folge. Dabei gelten die Ergebnisse als unabhängig.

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
