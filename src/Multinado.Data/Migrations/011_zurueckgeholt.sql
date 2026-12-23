-- 0.15.0: Mails, die der Nutzer in einem anderen Mailprogramm aus dem Multinado-Papierkorb zurückholt, erkennen und behalten.
-- message_id: Kennung der Mail (Kopfzeile Message-ID), bleibt beim Verschieben gleich, anders als die UID.
ALTER TABLE mail ADD COLUMN message_id TEXT NOT NULL DEFAULT '';
ALTER TABLE mail ADD COLUMN vom_nutzer_zurueck INTEGER NOT NULL DEFAULT 0;
CREATE INDEX IF NOT EXISTS ix_mail_message_id ON mail (konto_id, message_id);

-- Merker: welche Mails Multinado in den Papierkorb verschoben hat (nur die Kennung, keine Inhalte).
CREATE TABLE IF NOT EXISTS verschoben_merker (
    konto_id   INTEGER NOT NULL REFERENCES konto(id) ON DELETE CASCADE,
    message_id TEXT    NOT NULL,
    seit       TEXT    NOT NULL,
    PRIMARY KEY (konto_id, message_id)
);
