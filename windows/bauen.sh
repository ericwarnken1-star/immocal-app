#!/usr/bin/env bash
# Baut windows/ausgabe/ImmoCal-Setup.exe. Braucht: .NET SDK 8 und NSIS (läuft unter Linux und Windows).
set -euo pipefail
cd "$(dirname "$0")"
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' ImmoCal.csproj)
rm -rf ausgabe && mkdir -p ausgabe
dotnet build ImmoCal.csproj -c Release -o ausgabe/programm --nologo
makensis -V2 -INPUTCHARSET UTF8 -DVERSION="$version" -DPROGRAMM=ausgabe/programm -DAUSGABE=ausgabe/ImmoCal-Setup.exe setup.nsi
ls -l ausgabe/ImmoCal-Setup.exe
