# Auslieferung

## Paket bauen
```
powershell -File bin\paket.ps1
```
Ablauf: Versionsverlauf.md muss `## <Version>` enthalten → daraus `Resources\versionsverlauf.json` → Tests → Publish (self-contained, win-x64, nach D:\Dev\build\publish\Multinado) → `Auslieferung\releases\` leeren (außer .htaccess) → `vpk pack` (keine Portable, keine Deltas) → `bin\shared.ps1 -Projekt <Projektordner>` (Exit-Code wird geprüft).

Ergebnis in `Auslieferung\releases\`: `Multinado-win-Setup.exe`, `Multinado-<Version>-full.nupkg`, `RELEASES`, `releases.win.json`, `release.json`, `versionsverlauf.json`, `.htaccess` (no-cache).

## Upload
`Auslieferung\` ist 1:1 die Webseiten-Wurzel. Olli lädt per FTP hoch, nie mit „Fehlendes löschen“. Im Hauptverzeichnis keine .htaccess (gehört der Webseite). Reihenfolge siehe `shared\README.md`. Tag „live“ erst nach Ollis Meldung „hochgeladen“.

## Git ohne lokales Repo
```
powershell -File bin\git-push.ps1 -Nachricht "Build 0.10.x: kurz" [-Tag live]
```
Klont `kleinzeichen/multinado` nach D:\Dev\tmp\multinado-push, spiegelt den Projektordner (die .gitignore filtert), prüft die Sperrliste, committet als kleinzeichen, pusht und löscht den Temp-Ordner.

## Icon
`powershell -File bin\ico-bauen.ps1` baut `src\Multinado.App\Assets\Multinado.ico` aus `Medien\Multinado Basis Icon {16,32,48,256}x….png`.

## Entwickler-Selbsttest
`Multinado.exe --selbsttest` baut jede Seite auf und schreibt `%LOCALAPPDATA%\Multinado\selbsttest.txt`. `--bereich=Regeln` startet auf einer Seite.
