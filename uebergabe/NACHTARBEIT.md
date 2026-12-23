# Nachtarbeit 2026-12-22/23 – Zwischenstand (laufend aktualisiert)

Auftrag (Olli 2026-12-22 23:39): Multinado selbstständig fertig entwickeln; Abruf 1000–2000+ und Bestand nach und nach;
Einordnungen als Liste (Variante A); KI-Anbindung; Speicherort-Verlagerung; nach jeder Version QS mit Folgeschleife;
Abgleich gegen Projektziel/FACHSPEZIFIKATION/Rückmeldungen. Bei 5-h-Limit danach ohne Rückfrage weitermachen.
Regeln: kein Opus für Entwicklung und normale QS (QS mit sonnet), Verschieben/Löschen nur mit Testdaten (Fake-Postfach in Tests), keine MessageBox.

## QS-Ablauf (Olli 2026-12-22 23:50)
Nach jeder Version pruefroutine (sonnet) bis OK. Erst wenn sonnet-QS ohne offene Befunde UND alle Funktionen drin:
Abschluss-QS mit Opus (ausdrücklich gewünscht). Ergibt Opus Änderungen: beheben → sonnet-QS bis OK → wieder Opus, bis Opus absegnet.
Aktuelle QS-Stufe: Abschluss-QS (pruefroutine-final) mit sonnet über das Gesamtprojekt, danach Opus.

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
- [x] 0.11.0 fertig, QS (sonnet, 3 Runden) ok, Paket gebaut, gepusht 0768c8e (2026-12-23 01:06)
- [x] 0.12.0 Aufräumen + Hintergrundbetrieb, QS 3 Runden ok, gepusht 8159ada (01:21)
- [x] 0.13.0 KI-Anbindung, QS 4 Runden bestanden, gepusht 9cece58
- [x] 0.14.0 Spam-Verdacht kennzeichnen, .eml/Anhänge, Listen-Import/Regel-Export, Textfeld-Menü, Absturz-Nachfrage; QS 3 Runden bestanden, gepusht b595fca
- [ ] Abschluss-QS sonnet → Opus

## Nächster Schritt
Abschluss-QS sonnet (pruefroutine-final) bis BESTANDEN, dann Opus-QS bis Absegnung; danach FACHSPEZIFIKATION/OFFENE_PUNKTE/START_NEUER_CHAT aktualisieren und Bericht an Olli.
Bewusst nicht umgesetzt (braucht Olli): OAuth Gmail/Microsoft (App-Registrierung bei Google/Microsoft), Server-Skript fehler.php (Zugang aus ZUGAENGE_GEHEIM.md), Testzeitraum/Kauf (Preismodell offen), Code-Signierung.
