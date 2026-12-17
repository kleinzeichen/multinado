# Handbuch Multinado – Index

| Datei | Inhalt |
|---|---|
| FACHSPEZIFIKATION.md | Zweck, Regeln, Vorrang, Fristen, Sicherheit, Funktionsstand, Entscheidungen |
| AUSLIEFERUNG.md | Paket bauen, Upload-Ordner, Git ohne lokales Repo |
| ../SHARED_SPEC.md | Übergabeordner shared\ für das Projekt „Multinado Webseite“ |
| ../OFFENE_PUNKTE.md | Offene Punkte, fortlaufend nummeriert |
| ../IDEEN.md | Ideen für später |
| ../VERZEICHNISLISTE.md | Ordner und Dateien des Projekts |
| ../uebergabe/START_NEUER_CHAT.md | Einstieg für einen neuen Chat |

## Build-Berichte
### 0.10.0 (2026-12-17)
- Grundgerüst: Solution `src\Multinado.slnx`, 7 Projekte, Version zentral in `src\Directory.Build.props`.
- DB: Migrationen 001 Schema, 002 Einstellungen, 003 Filtervorlagen.
- Oberfläche: Übersicht (Probelauf), Postfächer, Regeln, Protokoll, Einstellungen, Hilfe, Info; Startfahne 1,5 s.
- IMAP nur lesend (MailKit 4.18.2). Passwörter per DPAPI.
- Tests: 19 grün (Regelwerk, Datenbank). QS-Runde 1: 2 wichtige Mängel (EndetMit-Grenze, unverschlüsseltes IMAP) und Hinweise behoben. Selbsttest `Multinado.exe --selbsttest` ohne Fehler (Debug und Release).
- Paket: Setup 77,1 MB, Full-Paket 69,8 MB; shared\ erzeugt (Warnungen nur für Domain- und Preis-Platzhalter).
