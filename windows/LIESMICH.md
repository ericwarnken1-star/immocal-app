# ImmoCal als Windows-Programm

`ImmoCal-Setup.exe` installiert ImmoCal für den angemeldeten Benutzer (kein Administrator-Passwort) und öffnet https://immocal.org in einem eigenen Fenster. Änderungen an der Webseite sind sofort im Programm. Eine neue Setup-Datei braucht es nur, wenn sich etwas in diesem Ordner ändert.

- **Bauen:** `./bauen.sh` unter Ubuntu 24.04 (`apt install dotnet-sdk-8.0 nsis`). Gleicher Stand ergibt dieselbe Datei. Version in `ImmoCal.csproj` hochzählen.
- **Testen:** Die GitHub-Action `Windows-Programm` baut die Datei und prüft sie auf echtem Windows. Der Prüfbau mit offenem Testanschluss wird nie ausgeliefert.
- **Signatur:** Die Datei ist nicht signiert. Windows zeigt deshalb beim ersten Start „Der Computer wurde durch Windows geschützt“. Mit eingeschalteter „Intelligenter App-Steuerung“ (Smart App Control) lässt sie sich gar nicht starten. Dann ImmoCal über Edge installieren.
- **Push-Nachrichten** kann WebView2 nicht. Wer sie am Computer möchte, installiert ImmoCal über Edge oder Chrome.
