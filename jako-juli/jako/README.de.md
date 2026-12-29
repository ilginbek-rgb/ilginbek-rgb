# Jako

[English](README.md) · **Deutsch** · [Türkçe](README.tr.md)

[← Jako & Juli](../README.de.md) · [Jako](README.de.md) · [Wie Jako lernt](research.de.md) · [Tagebuch](diary.de.md) · [Juli](../juli/README.de.md) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

**Am Eingang einer Baumhöhle liegt ein Ast. Woran erkennen wir, ob Jako ihn gesehen hat?**

Jako ist die Simulation eines männlichen Graupapageis in C# und WPF. Juli läuft in einem eigenen Programm. Ein [Beobachter](src/NestObservation.cs) hält getrennt fest, wann die Höhle im Blickfeld auftaucht und wann Jako sie als Ziel wählt. Dieser Unterschied ist wichtig für unsere gemeinsame Frage. [Was, wenn die beiden eines Tages Nachwuchs bekommen?](../juli/what-if.de.md)

[Tagebuch lesen](diary.de.md) · [Quellcode ansehen](src/) · [Tests prüfen](tests/) · [Mitmachen](../CONTRIBUTING.md)

[Vom Gewebe zum Nervensignal](biology.de.md) · [Jupyter](plantar.ipynb)

## Unter Windows kompilieren

Du brauchst Windows 10 oder 11 mit 64 Bit, .NET Framework 4.8, WPF, Windows ML, Windows PowerShell 5.1 oder PowerShell 7, Git und `curl.exe`. Die Oberfläche und die Testausgabe sind auf Türkisch. Eine eigene Entwicklungsumgebung ist optional. Öffne PowerShell in einem neuen Verzeichnis.

```powershell
git clone --filter=blob:none --sparse https://github.com/ilginbek-rgb/ilginbek-rgb.git
Set-Location ilginbek-rgb
git sparse-checkout set jako-juli/jako
Set-Location jako-juli/jako
.\Get-Models.ps1
.\build.ps1 -Test
```

[Get-Models.ps1](Get-Models.ps1) lädt sechs Pakete direkt von den Anbietern, prüft SHA-256 und kontrolliert [25 installierte Dateien](models.json). Für mehrere Installationen zuerst `.\Get-Models.ps1 -Cache C:\JakoCache` aufrufen und ab dem zweiten Mal `-Offline` ergänzen. Vor einer Weitergabe die [Lizenzhinweise](THIRD_PARTY.md) prüfen.

Der Testlauf erzeugt `Tunek.exe` und führt ein separates Prüfprogramm aus. Eine laufende Kopie vor dem erneuten Kompilieren im selben Ordner schließen. Mit `.\build.ps1` wird nur kompiliert.

## Eine Sitzung beginnen

Das ursprüngliche Profil erwartet genau eine IW 3000 mit der USB-Kennung `1BCF:28C4`. Für eine andere Kamera den Beispielnamen durch den vollständigen Windows-Gerätenamen ersetzen. Fehlt die Kamera oder ist der Name mehrdeutig, stoppt der Start. Die Auswahl gilt in diesem PowerShell-Fenster.

```powershell
$env:JAKO_CAMERA_NAME = 'Integrated Camera'
.\Tunek.exe
```

- **Freigabe.** Bei jedem Start fragt Jako nach Kamera und Mikrofon. Er braucht beides. Den angezeigten Kameranamen prüfen. „Bu oturum için izin ver“ erteilt die Freigabe für diese Sitzung. „Kapat“ schließt das Programm.
- **Freigabe der Umgebung.** Das erste Kästchen ist anfangs aktiviert. Es erlaubt die Desktop-Wahrnehmung und den lokalen 3D-Austausch. Zum Abschalten das Häkchen entfernen. Gesichter, Stimme und Besucher werden gesondert abgefragt. Nur mit Zustimmung der betroffenen Personen aktivieren.
- **Pflege.** Über das Papageiensymbol im Infobereich von Windows Wasser und Futter von Hand auffüllen. Beim nächsten Start zählt die verstrichene Zeit mit. Ein langer Mangel kann das Leben des simulierten Vogels beenden.
- **Privatsphäre.** Speicherstände, gelernte Wörter, optionale geschützte Gesichts- und Stimmmerkmale sowie die Umgebung liegen unter `%LOCALAPPDATA%\Tunek`. Diesen Ordner privat halten. Kopien unter demselben Windows-Konto teilen den Speicherstand. Für ein neues Individuum ein eigenes Windows-Konto verwenden.
- **Speicherstände.** Vor dem Update eine private Sicherung anlegen. Diese Version kann ältere Rufmuster lesen. Bei mehr als sechs Rufmustern eines Vogels oder zwölf Mustern aus der Umgebung können frühere Versionen den Speicherstand ablehnen. [Änderung am Klanggedächtnis](research.de.md#wer-hat-den-laut-erzeugt)
- **Farbe und Zeit.** Die Summen aus älteren Speicherständen bleiben erhalten. Für den [Vergleich von Farben bei ähnlicher Dauer](research.de.md#farbe-oder-zeit) braucht Jako neue Beobachtungen. Beim erneuten Speichern mit der vorigen Version gehen die neuen Zeitangaben verloren.

## Optionales Lernmodul

Die Grundversion läuft in C#. Das [Python-Modul](Mamba/ogrenme.py) lernt Zusammenhänge aus Zahlenwerten. Dafür Python 3 für 64 Bit mit dem Python-Launcher installieren und im selben Projektordner ausführen.

```powershell
py -3 -m venv .venv
.\.venv\Scripts\python.exe -m pip install numpy
.\build.ps1 -LearningTest
```

Mit `$env:JAKO_PYTHON = '0'` vor dem Start bleibt das Modul für diese Sitzung aus.

## Weiterverwenden

Für Jakos eigenen Code in diesem Ordner gilt die [MIT-Lizenz](LICENSE). Den Urheberrechts- und Erlaubnisvermerk in Kopien beibehalten. [Fremdmaterial](THIRD_PARTY.md) hat eigene Bedingungen. Die Freigabe ist auf diesen Ordner beschränkt. Profil, Filme und weitere Projekte bleiben eigenständig.
