-- Mitgelieferte Filtervorlagen (aus dem Vorläufer-Skript gmail_cleanup.js verallgemeinert).
-- Vorrang bei mehreren Treffern: Geschützt > Wichtig > Spam-Verdacht > Unerwünscht > Newsletter.
INSERT INTO regel (name, feld, vergleich, werte, kategorie, frist_tage, reihenfolge, aktiv, vorlage) VALUES
('Kennzeichen „behalten“ schützt', 'Kennzeichen', 'Gleich', 'behalten', 'Geschuetzt', NULL, 10, 1, 1),
('Rechnungen und Zahlungen', 'Betreff', 'Enthaelt', 'Rechnung
Mahnung
Zahlungserinnerung
Lastschrift
Kontoauszug', 'Wichtig', NULL, 20, 1, 1),
('Anwalt, Gericht, Behörden', 'Betreff', 'Enthaelt', 'Rechtsanwalt
Kanzlei
Gericht
Aktenzeichen
Finanzamt
Steuerbescheid
Bescheid
Behörde', 'Wichtig', NULL, 30, 1, 1),
('Verträge und Kündigungen', 'Betreff', 'Enthaelt', 'Vertrag
Kündigung
Vertragsänderung
Frist', 'Wichtig', NULL, 40, 1, 1),
('Spam von bekannten Diensten nur markieren', 'SpamOrdner', 'EndetMit', 'google.com
facebook.com
amazon.de
amazon.com
paypal.de
paypal.com
apple.com
microsoft.com
linkedin.com
xing.com
dropbox.com', 'SpamVerdacht', NULL, 50, 1, 1),
('Newsletter mit Abmeldelink', 'AbmeldeLink', 'Enthaelt', '', 'Newsletter', NULL, 60, 1, 1),
('Newsletter-Begriffe im Text', 'Text', 'Enthaelt', 'unsubscribe
abmelden
newsletter
abbestellen', 'Newsletter', NULL, 70, 1, 1);
