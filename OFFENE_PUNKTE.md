# Offene Punkte

1. Freigabe der Fachspezifikation durch Olli (Klärfragen 1–9 vom 2026-12-17 sind dort als Annahmen eingetragen).
2. Regelwerk `claude/projektvorgaben.md` liegt im Projekt nicht vor; Abgleich nachholen, sobald verfügbar.
3. Domain festlegen (Vorschlag multinado.de, netcup). Bis dahin Platzhalter in projekt.json und keine Update-Prüfung im Programm.
4. Icon und Wortmarke von Olli bestätigen lassen (Vorschlag mit Bildern im Thread vom 2026-12-17).
5. Ausführen-Modus: Verschieben in den Multinado-Papierkorb, Markieren, endgültiges Löschen nach Frist; je Postfach scharf schaltbar. Begründung: Kernfunktion; bewusst nach der Vorschau, damit Regeln erst geprüft werden. Gründliche Prüfung Pflicht; Opus während der Beta nur auf ausdrückliche Anforderung von Olli. Dazu Button „Papierkorb leeren“ (leert alles, nur auf Klick des Nutzers); automatisch gelöscht werden nur Mails, die die Frist erreicht haben.
6. Hintergrundbetrieb (Infobereich, Intervall, Start mit Windows). Einstellungen existieren, Wirkung folgt.
7. KI-Anbindung (Claude, ChatGPT, Gemini, Ollama) mit Zustimmungsdialog.
8. OAuth für Gmail und Microsoft 365/Outlook.com (Microsoft lässt IMAP mit Passwort nicht mehr zu).
9. Testzeitraum und Fehlerberichte (Opt-in) nach Regelwerk.
10. Datenschutztext rechtlich prüfen; Abschnitt Testzeit/Fehlerberichte ergänzen, sobald umgesetzt.
11. Screenshots für shared\images\screenshots (mit _texte.json) erzeugen, sobald die Oberfläche freigegeben ist.
12. Zweck der vier Motivbilder in projekt.json festlegen.
13. Code-Signierung (offen).
14. Preismodell (offen).
15. Jeder Probelauf schreibt alle angesehenen Mails erneut ins Protokoll (Duplikate). Mit dem Ausführen-Modus nur neue bzw. geänderte Einordnungen protokollieren (Merker je Mail-ID).
16. Server-Skript `api/fehler.php` für Absturzberichte fehlt (nimmt Text per POST an, legt ihn ab, ohne IP zu speichern); Zugang aus ZUGAENGE_GEHEIM.md. Bis dahin bleiben Berichte im lokalen Postausgang.
17. Datenschutztext: Abschnitt Absturzberichte in 0.10.1 angepasst; rechtliche Prüfung steht weiter aus (Punkt 10).
18. Abstürze außerhalb des Hauptthreads (Hintergrundaufgaben, Hilfefenster, harter Prozessabbruch) werden nur lokal abgelegt und nicht angeboten. Beim nächsten Start nachfragen, ob sie gesendet werden dürfen.
