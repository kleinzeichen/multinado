# Offene Punkte

1. ~~Freigabe der Fachspezifikation~~ erledigt 2026-12-18 (Entwurf freigegeben, Änderungen später möglich).
2. Regelwerk `claude/projektvorgaben.md` liegt im Projekt nicht vor; Abgleich nachholen, sobald verfügbar.
3. ~~Domain festlegen~~ erledigt 2026-12-18: multinado.email (multinado.de/.com/.app leiten weiter). Webseite und Domains betreut das Projekt „Multinado Webseite“.
4. ~~Icon und Wortmarke bestätigen~~ erledigt 2026-12-18. Markeneintragung vorerst nicht (Kosten).
5. ~~Ausführen-Modus: Verschieben in den Multinado-Papierkorb, Markieren, endgültiges Löschen nach Frist; je Postfach scharf schaltbar. Begründung: Kernfunktion; bewusst nach der Vorschau, damit Regeln erst geprüft werden. Gründliche Prüfung Pflicht; Opus während der Beta nur auf ausdrückliche Anforderung von Olli. Dazu Button „Papierkorb leeren“ (leert alles, nur auf Klick des Nutzers); automatisch gelöscht werden nur Mails, die die Frist erreicht haben.~~ umgesetzt 0.12.0.
6. ~~Hintergrundbetrieb (Infobereich, Intervall, Start mit Windows). Einstellungen existieren, Wirkung folgt.~~ umgesetzt 0.12.0.
7. ~~KI-Anbindung (Claude, ChatGPT, Gemini, Ollama) mit Zustimmungsdialog.~~ umgesetzt 0.13.0.
8. OAuth für Gmail und Microsoft 365/Outlook.com (Microsoft lässt IMAP mit Passwort nicht mehr zu).
9. Testzeitraum und Fehlerberichte (Opt-in) nach Regelwerk.
10. Datenschutztext rechtlich prüfen; Abschnitt Testzeit/Fehlerberichte ergänzen, sobald umgesetzt.
11. Screenshots für shared\images\screenshots (mit _texte.json) erzeugen, sobald die Oberfläche freigegeben ist.
12. Zweck der vier Motivbilder in projekt.json festlegen.
13. Code-Signierung (offen).
14. Preismodell (offen).
15. ~~Jeder Probelauf schreibt alle angesehenen Mails erneut ins Protokoll (Duplikate). Mit dem Ausführen-Modus nur neue bzw. geänderte Einordnungen protokollieren (Merker je Mail-ID).~~ umgesetzt 0.11.0 (Merker je Mail).
16. Server-Skript `api/fehler.php` für Absturzberichte fehlt (nimmt Text per POST an, legt ihn ab, ohne IP zu speichern); Zugang aus ZUGAENGE_GEHEIM.md. Bis dahin bleiben Berichte im lokalen Postausgang.
17. Datenschutztext: Abschnitt Absturzberichte in 0.10.1 angepasst; rechtliche Prüfung steht weiter aus (Punkt 10).
18. ~~Abstürze außerhalb des Hauptthreads (Hintergrundaufgaben, Hilfefenster, harter Prozessabbruch) werden nur lokal abgelegt und nicht angeboten. Beim nächsten Start nachfragen, ob sie gesendet werden dürfen.~~ umgesetzt 0.14.0.
19. ~~Speicherort verlagern (Datenbank und Daten an einen wählbaren Ort), Blaupause aus Talerwabe übernehmen (Wunsch Olli 2026-12-18). Dringlich: Installationsordner und Datenordner sind derzeit beide %LOCALAPPDATA%\Multinado; eine Deinstallation kann Datenbank und gespeicherte Zugänge mitlöschen.~~ umgesetzt 0.11.0.
20. ~~Einordnungen als eigene, bearbeitbare Liste (Name, Aktion, Frist) oder nur „Newsletter“ allgemeiner benennen: Entscheidung Olli offen (Vorschlag A: eigene Liste).~~ umgesetzt 0.11.0 (Variante A).
21. ~~Bild-Freigaben (Absender/Domain) sind nur in der Mail-Ansicht widerrufbar; eine eigene Liste zum Bearbeiten und Löschen fehlt noch (z. B. unter Einstellungen).~~ umgesetzt 0.13.0.
22. ~~KI als Entscheidungshilfe für unklare Fälle (z. B. Rundschreiben einer Kanzlei gegenüber persönlicher Post) mit der KI-Anbindung umsetzen (Punkt 7).~~ umgesetzt 0.13.0.
23. ~~Eingebautes Rechtsklick-Menü der Textfelder (Ausschneiden/Kopieren/Einfügen) ist im dunklen Design kaum lesbar; eigenes Menü setzen. Impliziten TextBlock-Stil durch vererbte Fensterfarbe ersetzen (Kontrast blauer Buttons, Farbe gewählter Tab).~~ Rechtsklick-Menü umgesetzt 0.14.0.
24. ~~Domain-Korrekturen aus dem Probelauf unter frühere Absender-Ausnahmen derselben Domain einreihen.~~ umgesetzt 0.14.0.
25. Datumsangabe der Mail (Kopfzeile Date) bestimmt die Newsletter-Frist; bei gefälschtem Datum ggf. Eingangsdatum (INTERNALDATE) verwenden – prüfen.
26. OAuth (Punkt 8) braucht eine App-Registrierung bei Google und Microsoft durch Olli (Client-ID); bis dahin Gmail nur mit App-Passwort, Microsoft gar nicht.
