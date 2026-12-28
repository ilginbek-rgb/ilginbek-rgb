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

## Was ein Test aussagen kann

Die [künstlichen Kontaktbilder](tests/vent-contact/) und die [zugehörigen Tests](tests/VentContactChecks.cs) richten zwei simulierte Körper gezielt aufeinander aus. Damit lassen sich Zeitmessungen der Programme vergleichen. Ob sich die Vögel im normalen Betrieb von sich aus nähern, bleibt offen.

Jakos Fortpflanzungszustand ist ein [Rechenmodell](src/ReproductiveState.cs). Nähe, ein Besuch in der Höhle, ein Ei, Befruchtung und Schlüpfen brauchen jeweils eigene Belege. Ein Küken ist bisher nicht bestätigt.

## Wo die Annahmen stecken

Im [Entscheidungscode](src/Brain.cs) haben Menschen mögliche Handlungen, Gewichte und Schwellen festgelegt. Gelernte Zusammenhänge können das Ergebnis ändern. Eine Gleichwertigkeit mit einem biologischen Gehirn oder ein Bewusstsein ist nicht nachgewiesen. [Julis Forschungsnotizen](../juli/research.de.md) beschreiben das andere Programm.
