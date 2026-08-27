#!/usr/bin/env bash
# Baut das Projekt aus WSL heraus mit dem Windows-SDK.
#
# Die Quellen liegen im WSL-Dateisystem, Windows sieht sie über \\wsl.localhost\...
# MSBuild kommt damit zurecht. Zwei Dinge nicht:
#   * Ausgabepfade müssen echte Windows-Pfade sein, sonst hängt dotnet.exe sie an den UNC-Pfad an.
#   * Der Windows-Installationsdienst kann keine MSI-Datenbank über UNC anlegen (Fehler 1631).
# Deshalb laufen Veröffentlichung und Paketbau in einem lokalen Ordner auf C: und das
# Ergebnis wird danach nach artifacts/ zurückkopiert.
set -euo pipefail

DOTNET="/mnt/c/Program Files/dotnet/dotnet.exe"
PS="/mnt/c/Windows/System32/WindowsPowerShell/v1.0/powershell.exe"

WURZEL="$(cd "$(dirname "$0")" && pwd)"
cd "$WURZEL"
ZIEL='C:\Users\dennis.buehring\Tools\IntelligentClipboard'
ZIEL_WSL="/mnt/c/Users/dennis.buehring/Tools/IntelligentClipboard"
STAGE='C:\Users\dennis.buehring\AppData\Local\IntelligentClipboardBuild'
STAGE_WSL="/mnt/c/Users/dennis.buehring/AppData/Local/IntelligentClipboardBuild"
ARTEFAKTE="$WURZEL/artifacts"

version() {
  grep -oP '(?<=<Version>)[^<]+' src/IntelligentClipboard.App/IntelligentClipboard.App.csproj
}

produktcode() {
  python3 -c "
import uuid, sys
ns = uuid.UUID('15006AD4-8CDF-4B91-B9E3-7972E630E10A')
print('{' + str(uuid.uuid5(ns, 'IntelligentClipboard ' + sys.argv[1])).upper() + '}')
" "$1"
}

# Die laufende Instanz hält ihre eigene .exe offen – vor dem Veröffentlichen beenden.
stoppen() {
  "$PS" -NoProfile -Command \
    "Stop-Process -Name IntelligentClipboard -Force -ErrorAction SilentlyContinue" >/dev/null 2>&1 || true
}

case "${1:-publish}" in
  build)
    "$DOTNET" build IntelligentClipboard.slnx --nologo
    ;;

  test)
    "$DOTNET" test IntelligentClipboard.slnx --nologo
    ;;

  # --- Entwicklungsschleife: schnell, rahmenabhängig, direkt startbar ------------------
  publish)
    "$DOTNET" test IntelligentClipboard.slnx --nologo
    stoppen
    "$DOTNET" publish src/IntelligentClipboard.App/IntelligentClipboard.App.csproj \
      -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true \
      -o "$ZIEL" --nologo
    echo "Fertig: $ZIEL_WSL/IntelligentClipboard.exe"
    ;;

  run)
    "$0" publish
    "$PS" -NoProfile -Command "Start-Process -FilePath '$ZIEL\\IntelligentClipboard.exe'"
    ;;

  stop)
    stoppen
    echo "Beendet."
    ;;

  log)
    tail -f "/mnt/c/Users/dennis.buehring/AppData/Roaming/IntelligentClipboard/log.txt"
    ;;

  # --- Verteilung: selbstenthaltenes MSI für Intune und PDQ Deploy --------------------
  package)
    VER="$(version)"
    PC="$(produktcode "$VER")"
    echo "Version $VER, ProductCode $PC"

    "$DOTNET" test IntelligentClipboard.slnx --nologo

    rm -rf "$STAGE_WSL"
    mkdir -p "$STAGE_WSL" "$ARTEFAKTE"

    "$DOTNET" publish src/IntelligentClipboard.App/IntelligentClipboard.App.csproj \
      -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false \
      -o "$STAGE\\publish" --nologo

    "$DOTNET" build deploy/Package/Package.wixproj -c Release --nologo \
      -p:ProductVersion="$VER" \
      -p:ProductCode="$PC" \
      -p:PublishDir="$STAGE\\publish\\" \
      -p:OutputPath="$STAGE\\msi\\" \
      -p:IntermediateOutputPath="$STAGE\\obj\\"

    cp "$STAGE_WSL/msi/IntelligentClipboard.msi" "$ARTEFAKTE/IntelligentClipboard-$VER.msi"

    # Die Eckdaten, die in Intune und PDQ eingetragen werden müssen, direkt mit ausgeben –
    # der ProductCode ändert sich mit jeder Version.
    cat > "$ARTEFAKTE/deployment-info.txt" <<INFO
Intelligent Clipboard $VER
==========================

Paket           artifacts/IntelligentClipboard-$VER.msi
ProductCode     $PC
UpgradeCode     {15006AD4-8CDF-4B91-B9E3-7972E630E10A}
Zielordner      %ProgramFiles%\Intelligent Clipboard\

Installation    msiexec /i "IntelligentClipboard-$VER.msi" /qn /norestart
Deinstallation  msiexec /x "$PC" /qn /norestart

Erkennung (Registrierung, 64 Bit)
  Schlüssel     HKEY_LOCAL_MACHINE\SOFTWARE\expert\IntelligentClipboard
  Wert          Version
  Vergleich     Zeichenfolge, gleich "$VER"

Erkennung (Datei, alternativ)
  Pfad          %ProgramFiles%\Intelligent Clipboard
  Datei         IntelligentClipboard.exe
  Vergleich     Version, ist mindestens $VER.0
INFO

    echo
    cat "$ARTEFAKTE/deployment-info.txt"
    echo
    ls -la "$ARTEFAKTE"
    ;;

  intunewin)
    VER="$(version)"
    MSI="$ARTEFAKTE/IntelligentClipboard-$VER.msi"
    [ -f "$MSI" ] || { echo "Erst ./build.sh package ausführen." >&2; exit 1; }

    # Das Werkzeug von Microsoft läuft nur unter Windows und mag keine UNC-Pfade,
    # deshalb wieder über den lokalen Ablageordner.
    rm -rf "$STAGE_WSL/intune"
    mkdir -p "$STAGE_WSL/intune/source" "$STAGE_WSL/intune/out"
    cp "$MSI" "$STAGE_WSL/intune/source/"
    cp "$ARTEFAKTE/tools/IntuneWinAppUtil.exe" "$STAGE_WSL/"

    "$STAGE_WSL/IntuneWinAppUtil.exe" \
      -c "$STAGE\\intune\\source" \
      -s "IntelligentClipboard-$VER.msi" \
      -o "$STAGE\\intune\\out" -q

    cp "$STAGE_WSL/intune/out/IntelligentClipboard-$VER.intunewin" "$ARTEFAKTE/"
    echo "Fertig: artifacts/IntelligentClipboard-$VER.intunewin"
    ;;

  *)
    echo "Aufruf: $0 [build|test|publish|run|stop|log|package|intunewin]" >&2
    exit 1
    ;;
esac
