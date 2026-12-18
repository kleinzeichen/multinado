# Start neuer Chat (Stichwort: Übergabe)

Projekt Multinado, Herausgeber kleinzeichen. Regeln: Projektprompt vom 2026-12-17 (Stack, Struktur, UI-Regeln) + `claude/projektvorgaben.md` (liegt noch nicht vor) + Projektgedächtnis. Alles zum Projekt nur in diesem Ordner.

Git: Repo `kleinzeichen/multinado` (main), **kein lokales .git**; Commit/Push nur über `bin\git-push.ps1`. Build/Git nur per PowerShell; .NET unter D:\Dev\dotnet (voller Pfad, DOTNET_CLI_HOME/NUGET_PACKAGES auf D:).

## Aktueller Stand (Build 0.10.1, 2026-12-18)
- 0.10.1 setzt Ollis Rückmeldungen vom 2026-12-18 um: eigene Dialoge statt MessageBox, Hilfefenster auf eigenem Thread mit Erklärung je Feld, Regeln direkt in der Liste schaltbar, Protokoll je Lauf und abschaltbar, Absturzberichte mit Abfrage, KI-Zugangsdaten (Anbindung folgt), Info mit Logo. 21 Tests grün, Selbsttest ok, QS (Sonnet) Runde 2 OK.
- Beta-Regel: kein Opus (auch nicht für Subagenten/QS), außer Olli fordert es ausdrücklich an.
- 0.10.0: Erste Beta gebaut: Postfächer, Regeln mit Vorlagen, Probelauf nur lesend, Protokoll mit CSV, Einstellungen, Hilfe, Info. 18 Tests grün, Selbsttest ohne Fehler.
- Setup in `Auslieferung\releases\`, shared\ erzeugt. Nicht hochgeladen (Domain offen).
- Offen zur Freigabe durch Olli: Fachspezifikation (Annahmen 1–9), Icon/Wortmarke. Nächstes Modul nach Freigabe: Ausführen-Modus (OFFENE_PUNKTE 5).

## Live-Stand
- Noch nichts live. Tag „live“ existiert nicht.
