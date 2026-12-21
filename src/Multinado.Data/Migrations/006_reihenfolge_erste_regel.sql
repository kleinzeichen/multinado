-- 0.10.2: Umstellung auf „erste passende Regel gewinnt“ und Hilfetext zur Abrufmenge.
-- Ab 0.10.2 entscheidet die erste passende Regel der Liste. Damit sich bestehende Regeln wie bisher verhalten,
-- wird die Reihenfolge einmalig nach dem alten Vorrang vergeben (Geschützt, Wichtig, Spam-Verdacht, Unerwünscht, Newsletter).
UPDATE regel SET reihenfolge = (
    SELECT x.rn * 10 FROM (
        SELECT id, ROW_NUMBER() OVER (ORDER BY CASE kategorie WHEN 'Geschuetzt' THEN 0 WHEN 'Wichtig' THEN 1 WHEN 'SpamVerdacht' THEN 2
            WHEN 'Unerwuenscht' THEN 3 WHEN 'Newsletter' THEN 4 ELSE 5 END, reihenfolge, id) AS rn
        FROM regel) x
    WHERE x.id = regel.id);

UPDATE einstellung SET bezeichnung = 'Mails je Abruf und Postfach',
    hilfe = 'So viele Mails sieht Multinado bei einem Probelauf je Postfach an, die neuesten zuerst. Posteingang und Spam-Ordner zählen zusammen. Mit „Weitere Mails laden“ in der Übersicht kommen die nächsten älteren dazu.'
 WHERE schluessel = 'abruf.anzahl_mails';
