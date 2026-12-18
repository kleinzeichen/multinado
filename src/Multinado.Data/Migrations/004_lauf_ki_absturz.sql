-- 0.10.1: Läufe im Protokoll, Protokoll abschaltbar, KI-Zugangsdaten, Absturzberichte statt Fehlerberichte, klarere Hilfetexte

CREATE TABLE lauf (
    id     INTEGER PRIMARY KEY AUTOINCREMENT,
    beginn TEXT NOT NULL DEFAULT (datetime('now')),
    art    TEXT NOT NULL DEFAULT 'Probelauf'
);
ALTER TABLE protokoll ADD COLUMN lauf_id INTEGER REFERENCES lauf(id) ON DELETE SET NULL;
CREATE INDEX ix_protokoll_lauf ON protokoll(lauf_id);

UPDATE einstellung SET bezeichnung = 'Mails im Papierkorb endgültig löschen nach (Tagen)',
 hilfe = 'So viele Tage bleibt eine Mail im Multinado-Papierkorb. Erst wenn eine Mail dort älter ist, löscht Multinado genau diese Mail endgültig vom Mailserver; jüngere Mails bleiben liegen. Den ganzen Papierkorb auf einmal leeren kannst nur du selbst per Button. 0 bedeutet: nie automatisch löschen.'
 WHERE schluessel = 'fristen.papierkorb_tage';

UPDATE einstellung SET hilfe = 'So viele Tage nach dem Eingang bleiben Newsletter und Werbung im Posteingang sichtbar. Danach verschiebt Multinado sie in den Multinado-Papierkorb. Eine Regel kann eine eigene Frist haben, die dann Vorrang hat.'
 WHERE schluessel = 'fristen.newsletter_tage';

UPDATE einstellung SET hilfe = 'Ohne KI arbeiten nur die Regeln. Mit KI kann Multinado Mails, die keine Regel sicher erkennt, zuverlässiger einordnen, z. B. eine Rechnung mit ungewöhnlichem Betreff. Bei Claude, ChatGPT und Gemini gehen dafür Absender, Betreff und ein kurzer Textauszug an diesen Anbieter; eine lokale KI (Ollama) bleibt auf diesem PC.
Die Anbindung an die KI folgt in einer späteren Version.'
 WHERE schluessel = 'ki.anbieter';

INSERT INTO einstellung (schluessel, wert, typ, auswahl, gruppe, bezeichnung, hilfe, reihenfolge) VALUES
('ki.api_schluessel', '', 'geheim', NULL, 'KI', 'API-Schlüssel',
 'Der Zugangsschlüssel zu deinem Konto beim KI-Anbieter (bei Anthropic, OpenAI oder Google in der Entwickler-Konsole erzeugen). Achtung: Ein Chat-Abo (z. B. Claude Pro oder ChatGPT Plus) enthält keinen API-Zugang; die Nutzung über API wird beim Anbieter getrennt abgerechnet. Einige Anbieter, z. B. Google Gemini, bieten ein kostenloses Kontingent mit Einschränkungen. Der Schlüssel wird verschlüsselt nur auf diesem PC gespeichert. Leer lassen, um einen gespeicherten Schlüssel zu behalten.', 20),
('ki.modell', '', 'text', NULL, 'KI', 'Modell',
 'Name des KI-Modells beim Anbieter. Leer lassen, dann nimmt Multinado ein passendes, günstiges Standardmodell. Nur ändern, wenn du ein bestimmtes Modell nutzen möchtest.', 30),
('ki.ollama_adresse', 'http://localhost:11434', 'text', NULL, 'KI', 'Adresse der lokalen KI',
 'Nur für die lokale KI: Adresse, unter der Ollama auf diesem PC oder im eigenen Netz läuft. Standard ist http://localhost:11434. Ollama ist kostenlos und schickt keine Daten ins Internet.', 40),
('protokoll.aktiv', '1', 'wahrheit', NULL, 'Protokoll', 'Protokoll führen',
 'Schreibt für jede angesehene Mail auf, wie sie eingeordnet wurde und welche Regel gegriffen hat. Wir halten das für die Nachvollziehbarkeit bei eventuellen Fehlern für sehr wichtig und raten davon ab, es auszuschalten.', 10),
('fehlerbericht.modus', 'Jedes Mal fragen', 'auswahl', 'Jedes Mal fragen|Immer ohne Nachfrage senden|Nie senden', 'Absturzberichte', 'Absturzberichte senden',
 'Gemeint sind Berichte über Programmabstürze und andere unerwartete Programmfehler. Bei „Jedes Mal fragen“ öffnet sich nach einem Fehler ein Fenster, in dem du den Bericht ansehen und entscheidest, ob er anonym an den Hersteller geht. Passwörter und Mailtexte werden nicht aufgenommen; E-Mail-Adressen, Dateipfade und dein Benutzername werden entfernt, soweit erkennbar. Weil Fehlermeldungen selten doch einzelne Angaben enthalten können (z. B. einen Servernamen), siehst du den Bericht vor dem Senden.', 10);

DELETE FROM einstellung WHERE schluessel = 'fehlerbericht.aktiv';
