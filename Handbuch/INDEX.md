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
### 0.10.2 (2026-12-21)
Testpunkte vom 2026-12-18: Abruf exakt mit Nachladen, Mail-Ansicht, Korrektur per Rechtsklick, Postfächer-Kontextmenü, Regeln mit UND-Bedingungen und „erste passende Regel“, Updates in der Fußleiste. Migrationen 005/006. 28 Tests, QS + Abschlussprüfung (Sonnet) bestanden. Push e3f0df3 (Übergabe-Nachtrag folgt im nächsten Push).

### 0.10.1 (2026-12-18)
- Umsetzung der Rückmeldungen zu 0.10.0 (siehe Versionsverlauf.md, FACHSPEZIFIKATION Abschnitt 10).
- Migration 004 (Tabelle lauf, protokoll.lauf_id, KI-Schlüssel/Modell/Ollama-Adresse, protokoll.aktiv, fehlerbericht.modus statt fehlerbericht.aktiv, neue Hilfetexte).
- Tests: 21 grün (neu: Protokoll-Läufe und Nachladen, Regeln alle an/aus). Selbsttest inkl. Hilfefenster, Meldung, Anonymisierung ok.
- QS: pruefroutine mit Sonnet (Beta, kein Opus). Runde 1: 3 wichtige Mängel (Absturzdienst ohne Schutz gegen Folgefehler, Pfad-Anonymisierung bei Leerzeichen, Fehler im Hilfethread) und 7 Hinweise, alle behoben bzw. in OFFENE_PUNKTE 18 vermerkt. Runde 2: OK.

### 0.10.0 (2026-12-17)
- Grundgerüst: Solution `src\Multinado.slnx`, 7 Projekte, Version zentral in `src\Directory.Build.props`.
- DB: Migrationen 001 Schema, 002 Einstellungen, 003 Filtervorlagen.
- Oberfläche: Übersicht (Probelauf), Postfächer, Regeln, Protokoll, Einstellungen, Hilfe, Info; Startfahne 1,5 s.
- IMAP nur lesend (MailKit 4.18.2). Passwörter per DPAPI.
- Tests: 19 grün (Regelwerk, Datenbank). QS-Runde 1: 2 wichtige Mängel (EndetMit-Grenze, unverschlüsseltes IMAP) und Hinweise behoben. Selbsttest `Multinado.exe --selbsttest` ohne Fehler (Debug und Release).
- Paket: Setup 77,1 MB, Full-Paket 69,8 MB; shared\ erzeugt (Warnungen nur für Domain- und Preis-Platzhalter).
