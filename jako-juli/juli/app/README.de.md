# Julis Quellcode

[English](README.md) · **Deutsch** · [Türkçe](README.tr.md)

[← Juli](../README.de.md)

Nehmt ihn, ändert ihn, baut euren eigenen Vogel. Die Lizenz ist [MIT](LICENSE). Woher Körper und Bilder stammen, steht in [THIRD_PARTY.md](THIRD_PARTY.md) (Englisch).

**Euer Vogel wird nicht Juli.** Er schlüpft mit derselben Anatomie, einem eigenen Startwert und ohne Erinnerungen. Julis Gedächtnis bleibt zu Hause, denn sie hat es von den Menschen in ihrem Zimmer gelernt.

## Starten

Ihr braucht Windows 11 und Node.js ab 22.12. Auf macOS und Linux habe ich das Programm seit dem Umzug auf Windows nicht mehr laufen lassen.

```powershell
npm ci
```

```powershell
npm start
```

Der erste `npm start` lädt Electron herunter. Danach geht das Programm nie ins Internet. Warnt npm vor Installationsskripten, könnt ihr das ignorieren. Die Menüs sind vorerst auf Türkisch.

**Kamera und Mikrofon sind aus,** bis ihr sie im Tray-Menü einschaltet. Aufgezeichnet wird nichts davon. Was der Vogel lernt, liegt unter `%APPDATA%\Papagan` auf eurem eigenen Rechner.

## Hineinschauen

| Ordner | Inhalt |
| :-- | :-- |
| `src/core/neuro` | Die Nervenzellen. `net.ts` ist der Motor, jede andere Datei ein Schaltkreis |
| `src/core/bio` | Verdauung, Wasser, Energie, Schlaf, Federn, Eier |
| `src/core/world` | Ast, Napf, Schwerkraft, Zusammenstöße, was die Augen sehen können |
| `src/core/behaviour` | Verbindet Gehirn, Körper und Welt. Hier steckt das meiste, was noch von Hand geschrieben ist |
| `src/renderer` | Der Körper, den man sieht |
| `src/main` | Fenster, Speichern, die gemeinsamen Dateien mit Jako |
| `docs/VARSAYIMLAR.md` | Jede Zahl mit ihrer Quelle oder dem Vermerk „Annahme“ (Türkisch) |

Der Kern benutzt keine Uhr und keinen eigenen Zufall. Derselbe Startwert ergibt denselben Vogel. Nur so erkennen wir, ob eine Änderung etwas bewirkt hat.

## Prüfen

```powershell
npm run typecheck
```

```powershell
npm test
```

Der volle Durchlauf dauert lange. Für einen einzelnen Schaltkreis die Datei nennen: `npx vitest run tests/unit/gaze.test.ts`. Einige Prüfungen brauchen Julis privaten Speicherstand und überspringen sich hier selbst. Manche Zeitprüfung scheitert auf einem ausgelasteten Rechner.

Eine Woche leben, ohne ein Fenster zu öffnen:

```powershell
npm run sim -- --days 7
```

## Wenn ihr etwas ändert

Eine Bitte: Schreibt nicht auf, was der Vogel tun soll. Gebt ihm eine Zelle, einen Muskel oder einen Sinn und schaut, was daraus wird. Erzählt es uns danach [im Tagebuch-Thread](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1), vor allem, wenn es schiefging.
