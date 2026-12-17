-- Standardwerte (per Dialog Einstellungen änderbar)
INSERT INTO einstellung (schluessel, wert, typ, auswahl, gruppe, bezeichnung, hilfe, reihenfolge) VALUES
('fristen.newsletter_tage', '3', 'ganzzahl', NULL, 'Fristen', 'Newsletter aufheben (Tage)',
 'So viele Tage bleiben Newsletter und Werbung im Posteingang sichtbar. Danach verschiebt Multinado sie in den Multinado-Papierkorb. Eine Regel kann eine eigene Frist haben.', 10),
('fristen.papierkorb_tage', '30', 'ganzzahl', NULL, 'Fristen', 'Papierkorb endgültig leeren nach (Tagen)',
 'Mails im Multinado-Papierkorb werden nach dieser Zeit auch auf dem Mailserver endgültig gelöscht. 0 bedeutet: nie automatisch löschen.', 20),
('abruf.intervall_minuten', '15', 'ganzzahl', NULL, 'Abruf', 'Postfächer prüfen alle (Minuten)',
 'Wie oft Multinado im Hintergrund nachsieht, ob neue Mails eingetroffen sind. Kleinere Werte belasten den Mailserver stärker.', 10),
('abruf.anzahl_mails', '200', 'ganzzahl', NULL, 'Abruf', 'Höchstens so viele neue Mails je Durchgang',
 'Begrenzt die Menge, die bei einem Durchgang je Postfach angesehen wird. Ältere Mails folgen beim nächsten Durchgang.', 20),
('start.mit_windows', '0', 'wahrheit', NULL, 'Start', 'Mit Windows starten',
 'Startet Multinado nach dem Anmelden bei Windows unauffällig im Infobereich neben der Uhr, damit die Postfächer auch ohne geöffnetes Fenster sortiert werden.', 10),
('ki.anbieter', 'Keine KI', 'auswahl', 'Keine KI|Claude (Anthropic)|ChatGPT (OpenAI)|Gemini (Google)|Lokale KI (Ollama)', 'KI', 'KI-Anbieter',
 'Ohne KI arbeiten nur die Regeln. Mit KI werden unklare Mails zusätzlich eingeordnet. Bei Claude, ChatGPT und Gemini gehen dafür Absender, Betreff und ein kurzer Textauszug an diesen Anbieter. Eine lokale KI bleibt auf diesem PC.', 10),
('fehlerbericht.aktiv', '0', 'wahrheit', NULL, 'Datenschutz', 'Fehlerberichte senden',
 'Bei einem Programmfehler wird ein anonymer technischer Bericht an den Hersteller geschickt. Inhalte von Mails und Zugangsdaten sind nie enthalten. Standardmäßig aus.', 10);
