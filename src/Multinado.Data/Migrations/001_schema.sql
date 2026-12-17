-- Grundschema Multinado 0.10.0

CREATE TABLE einstellung (
    schluessel  TEXT PRIMARY KEY,
    wert        TEXT NOT NULL,
    typ         TEXT NOT NULL DEFAULT 'text',      -- text | ganzzahl | wahrheit | auswahl
    auswahl     TEXT,                              -- bei typ=auswahl: Klartextwerte, getrennt durch |
    gruppe      TEXT NOT NULL,
    bezeichnung TEXT NOT NULL,
    hilfe       TEXT NOT NULL DEFAULT '',
    reihenfolge INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE konto (
    id                 INTEGER PRIMARY KEY AUTOINCREMENT,
    name               TEXT NOT NULL,
    adresse            TEXT NOT NULL,
    imap_server        TEXT NOT NULL,
    imap_port          INTEGER NOT NULL DEFAULT 993,
    ssl                INTEGER NOT NULL DEFAULT 1,
    benutzer           TEXT NOT NULL,
    passwort_geschuetzt BLOB,                      -- per Windows-DPAPI (aktueller Windows-Benutzer) verschlüsselt
    aktiv              INTEGER NOT NULL DEFAULT 1,
    vorschau           INTEGER NOT NULL DEFAULT 1, -- 1 = nur anzeigen, nichts verschieben oder löschen
    papierkorb_ordner  TEXT NOT NULL DEFAULT 'Multinado-Papierkorb',
    angelegt_am        TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE regel (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    name        TEXT NOT NULL,
    feld        TEXT NOT NULL,
    vergleich   TEXT NOT NULL,
    werte       TEXT NOT NULL DEFAULT '',          -- ein Wert je Zeile
    kategorie   TEXT NOT NULL,
    frist_tage  INTEGER,
    reihenfolge INTEGER NOT NULL DEFAULT 100,
    aktiv       INTEGER NOT NULL DEFAULT 1,
    vorlage     INTEGER NOT NULL DEFAULT 0         -- 1 = mitgelieferte Filtervorlage
);

CREATE TABLE protokoll (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    zeit        TEXT NOT NULL DEFAULT (datetime('now')),
    konto_id    INTEGER REFERENCES konto(id) ON DELETE SET NULL,
    absender    TEXT NOT NULL DEFAULT '',
    betreff     TEXT NOT NULL DEFAULT '',
    datum       TEXT,
    kategorie   TEXT NOT NULL,
    aktion      TEXT NOT NULL,
    regel_name  TEXT,
    vorschau    INTEGER NOT NULL DEFAULT 1
);
CREATE INDEX ix_protokoll_zeit ON protokoll(zeit);
