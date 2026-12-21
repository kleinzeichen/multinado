-- 0.10.2: Regeln mit mehreren Bedingungen (UND). Bisherige Einzelbedingung wird übernommen.
CREATE TABLE regel_bedingung (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    regel_id    INTEGER NOT NULL REFERENCES regel(id) ON DELETE CASCADE,
    position    INTEGER NOT NULL DEFAULT 0,
    feld        TEXT NOT NULL,
    vergleich   TEXT NOT NULL,
    werte       TEXT NOT NULL DEFAULT ''           -- ein Wert je Zeile, ODER-verknüpft
);
CREATE INDEX ix_regel_bedingung_regel ON regel_bedingung(regel_id, position);

INSERT INTO regel_bedingung (regel_id, position, feld, vergleich, werte)
SELECT id, 0, feld, vergleich, werte FROM regel;

ALTER TABLE regel DROP COLUMN feld;
ALTER TABLE regel DROP COLUMN vergleich;
ALTER TABLE regel DROP COLUMN werte;

-- Freigaben für Bilder in der Mail-Ansicht (Standard: keine Bilder)
CREATE TABLE bild_freigabe (
    id      INTEGER PRIMARY KEY AUTOINCREMENT,
    art     TEXT NOT NULL CHECK (art IN ('Absender','Domain')),
    wert    TEXT NOT NULL COLLATE NOCASE,
    UNIQUE (art, wert)
);
