# Intelligent Clipboard

Windows-Programm im Infobereich, das erkennt, wenn Tabellendaten aus Excel in der
Zwischenablage liegen. Beim Einfügen fragt es nach dem Zielformat und ersetzt den
Tabulator durch Pipe, Semikolon, Komma oder ein eigenes Trennzeichen – wahlweise
auch als Markdown-Tabelle, SQL-IN-Liste oder JSON.

## Bedienung

| Tastenkürzel | Wirkung |
|---|---|
| **Strg+V** | Wird abgefangen, sobald Tabellendaten erkannt wurden. Sonst ganz normales Einfügen. |
| **Strg+Umschalt+V** | Abfrage erzwingen – auch bei Text, den die Erkennung nicht als Tabelle einstuft. |
| **Strg+Alt+V** | Ohne Abfrage im zuletzt gewählten Format einfügen. |

Im Auswahlfenster wählen die Zifferntasten 1–9 direkt, Enter fügt im gewählten Format ein.
**Esc fügt unverändert ein** – der ursprüngliche Inhalt wird einfach durchgereicht, mit allen
Formaten: Ein kopierter Excel-Bereich bleibt dabei ein Raster und wird nicht zu Text. Wer gar
nichts einfügen will, nimmt *Abbrechen* (Alt+A) oder das Schließfeld. Die Vorschau zeigt das
Ergebnis vor dem Einfügen.

Nach dem Einfügen wird der ursprüngliche Inhalt wiederhergestellt – dieselbe Kopie
lässt sich also anschließend weiterhin als Raster in Excel einfügen.

Über das Symbol im Infobereich: *Aktiv/Pausiert*, Standardformat, Einstellungen,
Protokoll. Ein Doppelklick öffnet die Einstellungen.

## Formate

* **Tabulator (Original)** – stellt den Excel-Text zeichengenau wieder her
* **Pipe `|`**, **Semikolon `;`**, **Komma (CSV, RFC 4180)**, **eigenes Trennzeichen**
* **Markdown-Tabelle** – erste Zeile als Kopf, `|` maskiert, Umbrüche als `<br>`
* **SQL IN-Liste** – eine Spalte wird zu `'a', 'b', 'c'`, mehrere Spalten zu Tupeln
* **JSON** – mit Kopfzeile ein Array von Objekten, sonst Array von Arrays

Je Format einstellbar: Anführungszeichen (nie / nur wenn nötig / immer), Umgang mit
Zeilenumbrüchen in Zellen und ob eine einzelne kopierte Spalte zu einer Zeile
zusammengefasst wird.

## Was dabei bedacht ist

* Excel setzt Zellen mit Tabulator oder Zeilenumbruch in Anführungszeichen und
  verdoppelt innere `"`. Ein simples `Split('\t')` zerlegt genau diese Zellen falsch –
  hier parst ein Zustandsautomat.
* Ein Anführungszeichen mitten in der Zelle (`Rohr 5" lang`) quotet Excel *nicht*.
  Das Original-Profil hält sich exakt daran, CSV quotet nach RFC 4180 trotzdem.
* Das deutsche Dezimalkomma kollidiert mit dem CSV-Trennzeichen und wird gequotet.
  In der SQL-Liste bleibt `12,90` deshalb eine Zeichenkette, und `0815` behält
  durch Quoten seine führende Null.
* Der Tastatur-Hook macht nur Feldvergleiche. Windows hängt einen Hook aus, der
  länger als `LowLevelHooksTimeout` (300 ms) braucht; alle Arbeit läuft deshalb per
  `PostMessage` auf dem Oberflächen-Thread.
* Abgefangen wird nur, wenn wirklich Tabellendaten vorliegen. Fließtext mit einem
  versehentlichen Tabulator zählt nicht – ein falsch geschlucktes Strg+V ist teurer
  als eine verpasste Umwandlung.

## Grenzen

1. Programme **mit Administratorrechten** nehmen keine Eingabe von einem nicht
   erhöhten Prozess an. Dort greift Strg+V normal durch.
2. **Rechtsklick → Einfügen** erzeugt keinen Tastendruck und wird nicht abgefangen.
   Dafür ist Strg+Umschalt+V da.
3. Wiederhergestellt wird der ursprüngliche **Text**. Excel liest ihn wieder in Zellen
   ein, Formatierung und Formeln des OLE-Objekts gehen dabei verloren. In den
   Einstellungen lässt sich versuchsweise das vollständige Sichern aller Formate
   einschalten.

## Verteilung auf mehrere Arbeitsplätze

`./build.sh package` erzeugt ein maschinenweites, selbstenthaltenes MSI (~37 MB, keine
.NET-Vorbedingung auf dem Client), `./build.sh intunewin` verpackt es zusätzlich für Intune.
Installiert wird nach `%ProgramFiles%\Intelligent Clipboard\` – zwingend, weil AppLocker auf
den Clients für die Gruppe *Jeder* nur `%PROGRAMFILES%\*` und `%WINDIR%\*` freigibt.

Alle Angaben für Intune und PDQ Deploy stehen in
**[deploy/README-Rollout.md](deploy/README-Rollout.md)**, die versionsabhängigen Codes in
`artifacts/deployment-info.txt`.

### Fertige Pakete von GitHub

Selbst bauen muss man dafür nichts – GitHub Actions erzeugt dieselben Artefakte:

| Auslöser | Release | Version |
|---|---|---|
| Tag `v1.2.3` | `v1.2.3` | `1.2.3` – die freigegebene Fassung für den Rollout |
| Push auf `main` | `latest` | `1.2.3.<Laufnummer>` – Vorabversion zum Ausprobieren |

Jedes Release enthält das MSI, die `.intunewin`, `deployment-info.txt` mit dem ProductCode
und ein portables ZIP. Eine neue Version herausgeben:

```bash
# <Version> in src/IntelligentClipboard.App/IntelligentClipboard.App.csproj erhöhen, dann
git tag v1.2.3 && git push origin v1.2.3
```

Der Tag bestimmt die Versionsnummer. Weicht er von der csproj ab, gewinnt der Tag und der
Ablauf schreibt eine Warnung. Pull Requests bauen MSI und ZIP ebenfalls, hängen sie aber nur
als Workflow-Artefakt an – so fällt ein Fehler in `Package.wxs` auf, bevor ein Tag gesetzt ist.

Das portable ZIP ist nur zum Ausprobieren gedacht: unter AppLocker läuft eine `.exe`
außerhalb von `%ProgramFiles%` bei normalen Benutzern nicht.

## Entwicklung

Gebaut wird aus WSL heraus mit dem Windows-SDK (.NET 10):

```bash
./build.sh test      # Nur die Tests
./build.sh publish   # Tests + Veröffentlichung nach C:\Users\...\Tools\IntelligentClipboard
./build.sh run       # Veröffentlichen und starten
./build.sh stop      # Beenden
./build.sh log       # Protokoll mitlesen
./build.sh package   # Tests + selbstenthaltenes MSI nach artifacts/
./build.sh intunewin # .intunewin aus dem MSI erzeugen
```

`publish`/`run` sind die schnelle Entwicklungsschleife (rahmenabhängig, eine Datei),
`package` baut das Verteilpaket. Veröffentlichung und MSI-Bau laufen in einem lokalen Ordner
auf `C:`, weil der Windows-Installationsdienst über UNC keine MSI-Datenbank anlegen kann
(Fehler 1631).

Ausgabepfade müssen echte Windows-Pfade sein (`C:\…`), sonst hängt `dotnet.exe` sie
an den UNC-Pfad `\\wsl.localhost\…` an und der Build scheitert.

Aufbau:

* `src/IntelligentClipboard.Core` – Parser und Formatter, plattformfrei und vollständig
  unit-getestet (`net10.0`)
* `src/IntelligentClipboard.App` – WinForms-Programm im Infobereich (`net10.0-windows`)
* `tests/IntelligentClipboard.Core.Tests` – xunit, darunter eine Aufzeichnung aus einer
  echten Excel-Instanz als Regressionsfall

Einstellungen und Protokoll liegen unter `%APPDATA%\IntelligentClipboard\`.
