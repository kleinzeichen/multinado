# Nachtarbeit 2026-12-22/23 – Zwischenstand (laufend aktualisiert)

Auftrag (Olli 2026-12-22 23:39): Multinado selbstständig fertig entwickeln; Abruf 1000–2000+ und Bestand nach und nach;
Einordnungen als Liste (Variante A); KI-Anbindung; Speicherort-Verlagerung; nach jeder Version QS mit Folgeschleife;
Abgleich gegen Projektziel/FACHSPEZIFIKATION/Rückmeldungen. Bei 5-h-Limit danach ohne Rückfrage weitermachen.
Regeln: kein Opus für Entwicklung und normale QS (QS mit sonnet), Verschieben/Löschen nur mit Testdaten (Fake-Postfach in Tests), keine MessageBox.

## QS-Ablauf (Olli 2026-12-22 23:50)
Nach jeder Version pruefroutine (sonnet) bis OK. Erst wenn sonnet-QS ohne offene Befunde UND alle Funktionen drin:
Abschluss-QS mit Opus (ausdrücklich gewünscht). Ergibt Opus Änderungen: beheben → sonnet-QS bis OK → wieder Opus, bis Opus absegnet.
Aktuelle QS-Stufe: noch keine (Entwicklung 0.11.0).

## Versionsplan
- 0.11.0: Einordnungen-Liste (Tabelle kategorie, Regel.Kategorie = Record), lokaler Mailbestand (Tabelle mail, ordner_stand),
  schrittweises Einlesen im Hintergrund (2000 je Schritt, automatisch weiter), neue Übersicht (Kacheln, Suche, Filter),
  Speicherort-Verlagerung (bootstrap.json nach %APPDATA%\Multinado, Daten nach %LOCALAPPDATA%\Multinado-Daten, wählbar),
  Sicherung vor Migrationen, WAL.
- 0.12.0: Ausführen-Modus je Postfach (Verschieben in Multinado-Papierkorb, Löschen nach Frist, Papierkorb leeren, Wiederherstellen),
  Hintergrundbetrieb (Infobereich, Intervall, Start mit Windows, Einzelinstanz), Benachrichtigung bei Wichtigem.
- 0.13.0: KI-Anbindung (Claude, ChatGPT, Gemini, Ollama), Zustimmungsdialog, Bild-Freigaben-Liste, Textfeld-Kontextmenü.
- Danach: Abschluss-QS, Abgleich, Bericht.

## Stand
- [x] Domain: Behandlung + Kategorie-Record, Regelwerk.Entscheiden mit Frist aus Einordnung, Klartext.Behandlungen
- [x] Migration 007 geschrieben
- [ ] Repositories (Kategorien, Mails, Regel kategorie_id), Abgleich-Engine mit IPostfachVerbindung, App-Umbau
- [ ] Speicherort, Tests, Build, QS, Paket, Push 0.11.0

## Nächster Schritt
Repositories anpassen (RegelnRepository auf kategorie_id + Join), KategorienRepository, MailRepository.
