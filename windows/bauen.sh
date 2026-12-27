#!/usr/bin/env bash
# Baut windows/ausgabe/ImmoCal-Setup.exe. Braucht: .NET SDK 8 und NSIS (Ubuntu 24.04:
# apt install dotnet-sdk-8.0 nsis). Gleicher Quellstand ergibt Byte für Byte dieselbe Datei.
set -euo pipefail
cd "$(dirname "$0")"
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' ImmoCal.csproj)
export SOURCE_DATE_EPOCH=1798329600 # feste Zeitangabe
rm -rf ausgabe obj && mkdir -p ausgabe
dotnet build ImmoCal.csproj -c Release -o ausgabe/programm --nologo
find ausgabe/programm immocal.ico -exec touch -d @$SOURCE_DATE_EPOCH {} +
makensis -V2 -INPUTCHARSET UTF8 -DVERSION="$version" -DPROGRAMM=ausgabe/programm -DAUSGABE=ausgabe/ImmoCal-Setup.exe setup.nsi
sha256sum ausgabe/ImmoCal-Setup.exe
