#!/usr/bin/env bash
# Gibt die Eckdaten aus, die in Intune und PDQ eingetragen werden muessen.
# Der ProductCode aendert sich mit jeder Version, deshalb steht er hier und nicht
# in der eingecheckten Rollout-Dokumentation.
#
# Aufruf: deployment-info.sh <Version> <ProductCode>
set -euo pipefail

VER="${1:?Version fehlt}"
PC="${2:?ProductCode fehlt}"

# Der Dateiversionsvergleich in Intune erwartet vier Stellen. Eine Release-Version hat
# drei, ein Bau aus main hat die Laufnummer schon als vierte – deshalb auffuellen statt
# blind ".0" anhaengen.
DATEIVERSION="$VER"
while [ "$(printf '%s' "$DATEIVERSION" | tr -cd . | wc -c)" -lt 3 ]; do
  DATEIVERSION="$DATEIVERSION.0"
done

cat <<INFO
Intelligent Clipboard $VER
==========================

Paket           IntelligentClipboard-$VER.msi
ProductCode     $PC
UpgradeCode     {15006AD4-8CDF-4B91-B9E3-7972E630E10A}
Zielordner      %ProgramFiles%\Intelligent Clipboard\\

Installation    msiexec /i "IntelligentClipboard-$VER.msi" /qn /norestart
Deinstallation  msiexec /x "$PC" /qn /norestart

Erkennung (Registrierung, 64 Bit)
  Schlüssel     HKEY_LOCAL_MACHINE\SOFTWARE\expert\IntelligentClipboard
  Wert          Version
  Vergleich     Zeichenfolge, gleich "$VER"

Erkennung (Datei, alternativ)
  Pfad          %ProgramFiles%\Intelligent Clipboard
  Datei         IntelligentClipboard.exe
  Vergleich     Version, ist mindestens $DATEIVERSION
INFO
