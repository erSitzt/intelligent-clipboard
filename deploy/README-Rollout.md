# Verteilung auf mehrere Arbeitsplätze

## Kurz gefasst

Ein einziges Artefakt bedient beide Wege: **`artifacts/IntelligentClipboard-<Version>.msi`**,
maschinenweit, selbstenthalten (keine .NET-Vorbedingung), 37 MB.

| | |
|---|---|
| **PDQ Deploy** | Für Domänen-PCs im Firmennetz. Konsole ist auf diesem Rechner installiert (Version 20.0.5), Verteilung startet sofort. |
| **Intune** | Für Notebooks und alles außerhalb des Firmennetzes. Braucht die zusätzlich erzeugte `.intunewin`-Datei. |

Empfehlung: beides parallel, aufgeteilt nach Gerätetyp. Wer ohnehin auf Intune konsolidiert,
nimmt Intune für alles – der Weg funktioniert auch im Büro, nur langsamer in der Zustellung.

> Hinweis: Auf diesem Rechner ist die *Intune Management Extension* nicht installiert. Sie wird
> automatisch nachgezogen, sobald einem Gerät die erste Win32-App zugewiesen wird.

## Warum %ProgramFiles% nicht verhandelbar ist

Auf den Clients ist **AppLocker aktiv** (Regelsammlung „Exe" im Modus *Erzwingen*). Für die
Gruppe *Jeder* sind nur zwei Pfade freigegeben:

```
%PROGRAMFILES%\*     (Standardregel)
%WINDIR%\*           (Standardregel)
```

Alles andere braucht eine eigene Herausgeber-, Pfad- oder Hashregel. Eine Installation nach
`%LOCALAPPDATA%` oder in ein Benutzerverzeichnis würde deshalb **für normale Benutzer blockiert** –
sie liefe nur bei Administratoren, weil für die eine `*`-Regel existiert. Das Paket installiert
daher nach `%ProgramFiles%\Intelligent Clipboard\`, und damit ist **keine AppLocker-Änderung nötig**.

Auch die Installation selbst ist gedeckt: die Regelsammlung „Msi" erlaubt *Administratoren*
`*.*`, und sowohl Intune (als SYSTEM) als auch PDQ Deploy (als SYSTEM, Ablage unter
`%WINDIR%\AdminArsenal\`) laufen mit einem Token, das die Gruppe Administratoren enthält.

## Was das Paket auf dem Client tut

1. Legt `%ProgramFiles%\Intelligent Clipboard\` mit Programm und .NET-Laufzeit an (~110 MB).
2. Schreibt `HKLM\...\CurrentVersion\Run\IntelligentClipboard` → Autostart für **jeden** Benutzer
   des PCs, mit dem Argument `--autostart`.
3. Legt eine Startmenü-Verknüpfung an.
4. Schreibt `HKLM\SOFTWARE\expert\IntelligentClipboard` mit `Version` und `InstallPath` als
   Ankerpunkt für Erkennungsregeln und PDQ Inventory.
5. Beendet vor Installation und Deinstallation eine laufende Instanz (`taskkill`), damit kein
   Neustart verlangt wird. Das greift sitzungsübergreifend, also auch bei angemeldeten Benutzern.

Nicht angefasst werden die Einstellungen der Benutzer unter
`%APPDATA%\IntelligentClipboard\` – sie überstehen Updates und Deinstallation.

### Autostart abwählen

Der Eintrag liegt in HKLM und lässt sich von einem normalen Benutzer nicht löschen. Deshalb
wertet das Programm beim Start das Argument `--autostart` aus: Wer in den Einstellungen
*„Mit Windows starten"* abwählt, setzt damit ein Kennzeichen im eigenen Profil, und das Programm
beendet sich beim nächsten Anmelden sofort wieder. Da das Kennzeichen im Benutzerprofil liegt und
nicht in der Registrierung, **setzt kein Paketupdate diese Entscheidung zurück**.

## Intune – Win32-App

Datei: `artifacts/IntelligentClipboard-<Version>.intunewin` – aus `./build.sh intunewin`
oder aus dem GitHub-Release zum Tag `v<Version>`.

| Feld | Wert |
|---|---|
| App-Typ | Windows-App (Win32) |
| Name | Intelligent Clipboard |
| Herausgeber | expert Warenvertrieb GmbH |
| Kategorie | Produktivität (optional) |
| Installationsbefehl | `msiexec /i "IntelligentClipboard-<Version>.msi" /qn /norestart` |
| Deinstallationsbefehl | `msiexec /x "<ProductCode>" /qn /norestart` |
| Installationsverhalten | **System** |
| Geräteneustartverhalten | Keine spezifische Aktion |
| Betriebssystemarchitektur | x64 |
| Mindestbetriebssystem | Windows 10 21H2 |

`<ProductCode>` steht in `artifacts/deployment-info.txt` und **ändert sich mit jeder Version** –
er wird aus der Versionsnummer abgeleitet, ist also pro Version reproduzierbar.

**Erkennungsregel** – zwei gleichwertige Möglichkeiten:

* *MSI* – Intune liest den Produktcode beim Hochladen selbst aus der `.intunewin` aus; diese
  Regel ist mit einem Klick fertig.
* *Registrierung* – wenn die Erkennung versionsgenau sein soll:
  * Schlüsselpfad `HKEY_LOCAL_MACHINE\SOFTWARE\expert\IntelligentClipboard`
  * Wert `Version`, Erkennungsmethode *Zeichenfolgenvergleich*, Operator *Gleich*, Wert `<Version>`
  * **32-Bit-App auf 64-Bit-Clients: Nein**

**Rückgabecodes**: die Vorgaben passen (0 = Erfolg, 1641 und 3010 = Erfolg mit Neustart).

**Zuweisung**: an eine **Gerätegruppe** als *Erforderlich*. Eine Benutzerzuweisung funktioniert
zwar auch, aber das Programm ist ein Arbeitsplatzwerkzeug und der Autostart gilt ohnehin für
alle Benutzer des Geräts.

## PDQ Deploy

Es liegt bewusst **keine fertige XML-Datei zum Importieren** bei: das Exportformat ist an die
Konsolenversion gebunden, und eine geratene Datei kostet beim Import mehr Zeit, als das Paket
von Hand anzulegen dauert. Die folgenden Angaben sind vollständig.

**Paket anlegen** – *Neues Paket*, Name `Intelligent Clipboard <Version>`, Version `<Version>`.

**Schritt 1 – Install**

| Feld | Wert |
|---|---|
| Install File | `IntelligentClipboard-<Version>.msi` |
| Parameters | `/qn /norestart` |
| Success Codes | `0, 1641, 3010` |
| Run As | *Deploy User (Interactive)* nicht nötig – Standard (SYSTEM) genügt |

**Paketbedingungen** (Reiter *Conditions*): Architektur *64-bit*, Betriebssystem *Windows 10 / 11*.

**Deinstallation** als eigenes Paket, Schritt vom Typ *Command*:

```
msiexec /x "<ProductCode>" /qn /norestart
```

**Erkennung in PDQ Inventory**: entweder über *Programs* (Anzeigename „Intelligent Clipboard")
oder über einen Registry-Scanner auf
`HKLM\SOFTWARE\expert\IntelligentClipboard\Version`. Damit lässt sich eine dynamische Sammlung
„hat noch nicht Version X" bauen und als Ziel für die Verteilung verwenden.

## Aktualisierung

1. `<Version>` in `src/IntelligentClipboard.App/IntelligentClipboard.App.csproj` erhöhen.
2. Paket erzeugen – entweder von Hand mit `./build.sh package && ./build.sh intunewin`,
   oder über GitHub: `git tag v<Version> && git push origin v<Version>`. Der Tag baut
   dieselben Dateien und hängt sie an ein Release. Der ProductCode wird in beiden Fällen
   aus der Versionsnummer abgeleitet und ist deshalb identisch.
3. Neues MSI verteilen. Das Paket ist als *Major Upgrade* eingerichtet: die alte Version wird
   automatisch entfernt, eine laufende Instanz vorher beendet. Kein Neustart, keine
   Deinstallation von Hand.
4. In Intune den **Deinstallationsbefehl auf den neuen ProductCode** anpassen (oder Supersedence
   verwenden), in PDQ das Deinstallationspaket entsprechend.

> **Nach einem Update läuft das Programm erst wieder ab der nächsten Anmeldung.** Das Setup
> beendet die laufende Instanz, startet sie aber nicht neu – ein maschinenweiter Installer
> kann nicht sauber in die Sitzung eines angemeldeten Benutzers hineinstarten. Verteilung
> deshalb möglichst außerhalb der Arbeitszeit einplanen, sonst fehlt den Benutzern bis zur
> nächsten Anmeldung das Symbol im Infobereich.

## Nach dem Rollout prüfen

```powershell
# Installiert und in welcher Version?
Get-ItemProperty 'HKLM:\SOFTWARE\expert\IntelligentClipboard'

# Autostart gesetzt?
Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run' -Name IntelligentClipboard

# Läuft es in der Sitzung des Benutzers?
Get-Process IntelligentClipboard -ErrorAction SilentlyContinue
```

Das Programm protokolliert je Benutzer nach
`%APPDATA%\IntelligentClipboard\log.txt` – dort steht insbesondere, ob der Tastatur-Hook
gesetzt werden konnte und ob die Tastenkürzel frei waren.

## Fehlersuche

| Symptom | Ursache |
|---|---|
| Programm startet nicht, keine Meldung | AppLocker. Prüfen: Ereignisanzeige → *Anwendungs- und Dienstprotokolle → Microsoft → Windows → AppLocker → EXE and DLL*. Sollte bei `%ProgramFiles%` nicht auftreten. |
| Strg+Umschalt+V wirkungslos | Tastenkürzel ist von einem anderen Programm belegt; steht so im Protokoll. In den Einstellungen abschaltbar. |
| Strg+V wird in einem Programm nicht abgefangen | Zielprogramm läuft mit Administratorrechten. Bekannte Grenze, siehe Haupt-README. |
| Installation verlangt Neustart | Sollte durch das Beenden der laufenden Instanz nicht vorkommen; im MSI-Protokoll nach `LaufendeInstanzBeenden` suchen. |
