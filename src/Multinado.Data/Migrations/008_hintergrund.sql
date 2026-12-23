-- 0.12.0: Hintergrundbetrieb im Infobereich und Hinweis auf neue wichtige Mails
INSERT INTO einstellung (schluessel, wert, typ, auswahl, gruppe, bezeichnung, hilfe, reihenfolge) VALUES
('start.in_infobereich', '1', 'wahrheit', NULL, 'Start', 'Beim Schließen im Infobereich weiterlaufen',
 'Schließt du das Fenster, läuft Multinado unauffällig im Infobereich neben der Uhr weiter und ruft die Postfächer weiter im eingestellten Abstand ab. Über das Symbol dort öffnest oder beendest du Multinado. Bei „Nein“ beendet das Schließen das Programm.', 20),
('start.hinweis_wichtig', '1', 'wahrheit', NULL, 'Start', 'Bei neuen wichtigen Mails benachrichtigen',
 'Kommt eine neue Mail an, die dir nach deinen Regeln vorgelegt wird (z. B. eine Rechnung oder Post vom Anwalt), zeigt Windows unten rechts einen kurzen Hinweis mit Absender und Betreff. Beim allerersten Einlesen eines Postfachs gibt es keine Hinweise.', 30);
UPDATE einstellung SET hilfe = 'Startet Multinado nach dem Anmelden bei Windows unauffällig im Infobereich neben der Uhr, damit die Postfächer auch ohne geöffnetes Fenster abgerufen und aufgeräumt werden.' WHERE schluessel = 'start.mit_windows';
