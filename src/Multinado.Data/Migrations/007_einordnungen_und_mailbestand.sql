-- 0.11.0: Einordnungen als eigene, bearbeitbare Liste; lokaler Mailbestand (nur Kopfdaten) für das schrittweise Einlesen.

CREATE TABLE kategorie (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    name         TEXT NOT NULL UNIQUE COLLATE NOCASE,
    behandlung   TEXT NOT NULL CHECK (behandlung IN ('Behalten','Vorlegen','Schuetzen','NachFrist','Sofort','Markieren')),
    frist_tage   INTEGER,
    reihenfolge  INTEGER NOT NULL DEFAULT 100,
    beschreibung TEXT NOT NULL DEFAULT ''          -- wofür die Einordnung gedacht ist (Hilfe für die KI)
);

INSERT INTO kategorie (id, name, behandlung, frist_tage, reihenfolge, beschreibung) VALUES
(1, 'Geschützt', 'Schuetzen', NULL, 10, 'Mails, die nie verschoben oder gelöscht werden dürfen.'),
(2, 'Wichtig', 'Vorlegen', NULL, 20, 'Rechnungen, Mahnungen, Post von Anwalt, Gericht, Behörden, Finanzamt, Verträge und Kündigungen, persönliche Nachrichten mit Handlungsbedarf.'),
(3, 'Spam-Verdacht', 'Markieren', NULL, 30, 'Liegt im Spam-Ordner, stammt aber von einem bekannten Dienst und sollte selbst angesehen werden.'),
(4, 'Unerwünscht', 'Sofort', NULL, 40, 'Werbung und Spam, die niemand lesen will.'),
(5, 'Newsletter', 'NachFrist',
    COALESCE((SELECT CAST(wert AS INTEGER) FROM einstellung WHERE schluessel = 'fristen.newsletter_tage'), 3),
    50, 'Newsletter, Rundschreiben und Werbung von Absendern, die man kennt; nach ein paar Tagen uninteressant.'),
(6, 'Behalten', 'Behalten', NULL, 15, 'Normale Post, die einfach im Posteingang bleiben soll. Nützlich für Ausnahmen, z. B. einen Absender, den eine andere Regel sonst aufräumen würde.');

ALTER TABLE regel ADD COLUMN kategorie_id INTEGER REFERENCES kategorie(id);
UPDATE regel SET kategorie_id = CASE kategorie
    WHEN 'Geschuetzt' THEN 1 WHEN 'Wichtig' THEN 2 WHEN 'SpamVerdacht' THEN 3 WHEN 'Unerwuenscht' THEN 4 WHEN 'Newsletter' THEN 5 WHEN 'Normal' THEN 6 ELSE 2 END;
ALTER TABLE regel DROP COLUMN kategorie;

DELETE FROM einstellung WHERE schluessel = 'fristen.newsletter_tage';

-- Lokaler Mailbestand: nur was zum Einordnen nötig ist (Absender, Betreff, Datum, kurzer Textauszug, Merkmale). Kein Volltext, keine Anhänge.
CREATE TABLE mail (
    id                INTEGER PRIMARY KEY AUTOINCREMENT,
    konto_id          INTEGER NOT NULL REFERENCES konto(id) ON DELETE CASCADE,
    ordner            TEXT NOT NULL,
    uid               INTEGER NOT NULL,
    absender          TEXT NOT NULL DEFAULT '',
    betreff           TEXT NOT NULL DEFAULT '',
    datum             TEXT NOT NULL,                -- UTC, yyyy-MM-ddTHH:mm:ssZ
    auszug            TEXT NOT NULL DEFAULT '',
    abmeldelink       INTEGER NOT NULL DEFAULT 0,
    spam              INTEGER NOT NULL DEFAULT 0,   -- liegt im Spam-Ordner
    papierkorb        INTEGER NOT NULL DEFAULT 0,   -- liegt im Multinado-Papierkorb
    papierkorb_seit   TEXT,                         -- UTC, seit wann im Multinado-Papierkorb
    kennzeichen       TEXT NOT NULL DEFAULT '',     -- ein Kennzeichen je Zeile
    erledigt          INTEGER NOT NULL DEFAULT 0,   -- vorgelegte Mail wurde vom Nutzer als erledigt markiert
    ki_kategorie_id   INTEGER REFERENCES kategorie(id) ON DELETE SET NULL,
    ki_gefragt        INTEGER NOT NULL DEFAULT 0,
    protokolliert     TEXT,                         -- zuletzt protokollierter Stand (Einordnung|Aktion), gegen Doppeleinträge
    UNIQUE (konto_id, ordner, uid)
);
CREATE INDEX ix_mail_konto_datum ON mail(konto_id, datum);

CREATE TABLE ordner_stand (
    konto_id    INTEGER NOT NULL REFERENCES konto(id) ON DELETE CASCADE,
    ordner      TEXT NOT NULL,
    uidvalidity INTEGER NOT NULL,
    gesamt      INTEGER NOT NULL DEFAULT 0,
    PRIMARY KEY (konto_id, ordner)
);

ALTER TABLE konto ADD COLUMN letzter_abruf TEXT;

UPDATE einstellung SET wert = '2000' WHERE schluessel = 'abruf.anzahl_mails' AND CAST(wert AS INTEGER) < 2000;
UPDATE einstellung SET bezeichnung = 'Mails je Einleseschritt',
    hilfe = 'Multinado liest den ganzen Bestand deiner Postfächer nach und nach ein, die neuesten Mails zuerst. Diese Zahl legt fest, wie viele Mails je Schritt und Postfach geholt werden, bevor die Übersicht aktualisiert wird. Danach geht es automatisch weiter, bis alles eingelesen ist. Größere Werte sind etwas schneller, kleinere zeigen früher erste Ergebnisse.'
 WHERE schluessel = 'abruf.anzahl_mails';

INSERT INTO einstellung (schluessel, wert, typ, auswahl, gruppe, bezeichnung, hilfe, reihenfolge) VALUES
('ki.darf_aufraeumen', '0', 'wahrheit', NULL, 'KI', 'KI darf aufräumen',
 'Nein (empfohlen): Ordnet die KI eine Mail einer Einordnung zu, die in den Papierkorb führt, wird das nur als Vorschlag angezeigt; die Mail bleibt liegen. Ja: Die KI-Einordnung wird wie eine Regel ausgeführt. Regeln gehen der KI immer vor.', 50);
