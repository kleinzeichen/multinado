# Versionsverlauf

## 0.15.1
- Ohne „KI darf aufräumen“ setzt die KI auch keine Kennzeichen mehr auf dem Server, sie macht nur Vorschläge.
- Zwei Postfächer können nicht mehr denselben Namen haben (sonst wären sie in der Übersicht nicht zu unterscheiden).
- Sehr große oder kaputte HTML-Mails lassen die Textansicht nicht mehr hängen.
- Liefert ein Server zu einzelnen Mails keine Daten, bleibt das Einlesen nicht mehr hängen.
- Texte präzisiert: Fristen zählen ab dem Datum der Mail; geschützte und wichtige Mails werden nie *automatisch* verschoben.

## 0.15.0
- **Mehr Schutz vor ungewolltem Löschen**: Kennzeichen wie „behalten“, die du nachträglich in einem anderen Mailprogramm setzt, wirken beim nächsten Abruf, auch im Papierkorb. Geschützte Mails im Papierkorb werden nie endgültig gelöscht.
- Holst du eine Mail in einem anderen Mailprogramm aus dem Multinado-Papierkorb zurück, räumt Multinado sie nicht erneut auf („bleibt (von dir zurückgeholt)“).
- Ist die KI abgeschaltet, räumen ihre früheren Einordnungen nichts mehr auf.
- Neue Spalte **Zustand** unter Postfächer; schlägt ein Abruf im Hintergrund fehl, erscheint ein Hinweis im Infobereich.
- Spam-Ordner werden auch bei Servern ohne Ordnerkennzeichnung an üblichen Namen erkannt.
- Aufräumen läuft direkt nach dem Einlesen, die KI-Einordnung danach.
- Bilder in Mails werden im privaten Modus geladen (kein dauerhafter Cache, keine Cookies).
- Absturzberichte: „Nie senden“ verwirft auch noch nicht gesendete Berichte.
- Mehrfachauswahl in der Übersicht bleibt bei Aktualisierungen erhalten. Fristen sind auf 10 Jahre begrenzt.

## 0.14.0
- **Spam-Verdacht** wird bei Postfächern, die aufräumen, auf dem Server gekennzeichnet („SpamVerdacht“, bei Gmail als Label) und nie verschoben oder gelöscht.
- **Mail speichern (.eml)** und **Anhänge speichern** in der Mail-Ansicht, z. B. für Rechnungen und die Ablage.
- **Regeln**: Absender- und Domainlisten aus CSV, TXT oder Excel importieren; alle Regeln als Excel-Tabelle exportieren.
- Eine Domain-Korrektur reiht sich hinter frühere Ausnahmen für einzelne Absender derselben Domain ein, damit diese weiter gelten.
- Textfelder haben ein eigenes Rechtsklick-Menü im Design der App (Ausschneiden, Kopieren, Einfügen, Alles markieren).
- Fehler im Hintergrund werden beim nächsten Start einmal zum Senden angeboten.

## 0.13.0
- **KI-Anbindung**: Mit eigenem Konto bei Claude (Anthropic), ChatGPT (OpenAI), Gemini (Google) oder einer lokalen KI (Ollama) ordnet Multinado Mails ein, auf die keine Regel passt. Regeln gehen immer vor; KI-Einordnungen sind in der Übersicht mit „(KI)“ gekennzeichnet. Ohne „KI darf aufräumen“ bleiben KI-Vorschläge zum Aufräumen nur Vorschläge.
- Vor dem ersten Einsatz eines Cloud-Anbieters fragt Multinado nach deiner Zustimmung. Übermittelt werden nur Absender, Betreff und die ersten 300 Zeichen.
- Das Modell wählt Multinado selbst, wenn das Feld leer bleibt (bei ChatGPT und Gemini das neueste günstige Modell aus deinem Konto). Neue Buttons „KI testen“ und „KI-Einordnungen zurücksetzen“, neue Einstellung „Höchstens so viele Mails je Abruf an die KI“ (Standard 200).
- Einstellungen: neuer Abschnitt „Bilder in Mails“ zum Ansehen und Entfernen der Bild-Freigaben.

## 0.12.0
- **Aufräumen**: Unter „Postfächer“ lässt sich „Nur Vorschau“ jetzt je Postfach ausschalten. Dann verschiebt Multinado bei jedem Abruf, was nach deinen Regeln aufgeräumt wird, in den Ordner „Multinado-Papierkorb“ auf dem Mailserver und löscht es dort nach der eingestellten Frist (Standard 30 Tage) endgültig. Vor dem Einschalten zeigt Multinado, wie viele Mails das sofort beträfe. Geschützte und wichtige Mails werden nie verschoben.
- Übersicht, Rechtsklick bei Postfächern, die aufräumen: „Jetzt in den Papierkorb“ und „Aus dem Papierkorb zurückholen …“, auch für mehrere markierte Mails. Beim Zurückholen legt Multinado auf Wunsch eine Regel an, die den Absender künftig behält. Neuer Button „Papierkorb leeren …“ mit Rückfrage.
- Das Protokoll unterscheidet Vorschau und tatsächlich Ausgeführtes („in den Papierkorb verschoben“, „endgültig gelöscht“, „zurückgeholt“).
- **Hintergrund**: Beim Schließen läuft Multinado im Infobereich neben der Uhr weiter und ruft weiter ab. „Mit Windows starten“ funktioniert jetzt. Neue Einstellungen: „Beim Schließen im Infobereich weiterlaufen“ und „Bei neuen wichtigen Mails benachrichtigen“ (Hinweis von Windows mit Absender und Betreff).
- Multinado läuft nur einmal: Ein zweiter Start holt das vorhandene Fenster nach vorn.
- Die Postfach-Liste zeigt den Modus (nur Vorschau, räumt auf, ausgeschaltet); die Seitenleiste unten, ob Multinado auf dem Mailserver etwas verändert.

## 0.11.0
- Multinado liest jetzt den **ganzen Bestand** deiner Postfächer ein, die neuesten Mails zuerst, in Schritten von 2000 Mails (einstellbar), und macht automatisch weiter, bis alles eingelesen ist. Auch Postfächer mit über 10 000 Mails lassen sich so komplett sichten. Danach kommen bei jedem Abruf nur die neuen Mails dazu; vom Server verschwundene Mails verschwinden auch in Multinado.
- Abruf automatisch kurz nach dem Start und danach im eingestellten Abstand. Der Button „Jetzt abrufen“ startet sofort, „Abruf anhalten“ hält an.
- Neue **Übersicht** statt Probelauf: Kacheln mit der Anzahl je Einordnung (Klick filtert), „Wichtig offen“ für alles, was dir vorgelegt wird, „Ohne Einordnung“ für Mails, zu denen noch eine Regel fehlt, dazu Suche in Absender und Betreff und Auswahl des Postfachs. Vorgelegte Mails lassen sich per Rechtsklick als erledigt markieren. Neu im Rechtsklick: „Eigene Regel aus dieser Mail anlegen …“.
- Neue Seite **Einordnungen**: Die Fächer (Wichtig, Newsletter, Unerwünscht …) sind jetzt eine eigene Liste. Du kannst eigene anlegen, z. B. „Vereinspost – nach 14 Tagen in den Papierkorb“, und bestehende umbenennen, ändern oder löschen. Die Newsletter-Frist steht jetzt dort statt in den Einstellungen.
- **Speicherort**: Die Daten liegen jetzt getrennt vom Programm im Ordner „Multinado-Daten“ und bleiben so bei Updates und Deinstallation erhalten. Vorhandene Daten werden beim ersten Start automatisch übernommen. In den Einstellungen lässt sich der Datenordner ändern, z. B. auf ein anderes Laufwerk.
- Vor jedem Update, das die Datenbank verändert, legt Multinado eine Sicherung an (die letzten fünf bleiben).
- Postfächer zeigen, wie viele Mails schon eingelesen sind und wann zuletzt abgerufen wurde.
- Das Protokoll trägt eine Mail nur noch ein, wenn sich ihre Einordnung ändert, und bleibt auch bei großen Postfächern flüssig.

## 0.10.2
- Das Startbild bleibt etwas länger stehen (2 Sekunden).
- Multinado kennt jetzt seine Webseite multinado.email: Prüfung auf neue Versionen und, nach deiner Zustimmung, Versand von Absturzberichten an diese Adresse.
- Updates: Multinado prüft beim Start und alle vier Stunden auf eine neue Version, zeigt unten rechts einen Hinweis, fragt vor der Installation und zeigt den Fortschritt in der Fußleiste. Auf der Info-Seite gibt es den Button „Nach Updates suchen“; die Versionsnummer dort ist kein Link mehr.
- Probelauf: Die eingestellte Anzahl gilt jetzt genau, Posteingang und Spam-Ordner zusammen (vorher wurde sie je Ordner gezählt). Mit „Weitere Mails laden“ kommen die nächsten älteren Mails dazu. Die Liste bleibt beim Seitenwechsel erhalten.
- Probelauf: Doppelklick zeigt die ganze Mail als reinen Text. Bilder lassen sich nach einem Sicherheitshinweis für diese Mail, diesen Absender oder seine Domain einblenden. Rechtsklick legt fest, wie Mails dieses Absenders oder dieser Domain künftig eingeordnet werden; die Regel kommt oben in die Liste, direkt hinter die Schutzregeln.
- Postfächer: Rechtsklick mit Abrufen, Bearbeiten und Löschen; Doppelklick ruft nur dieses Postfach ab.
- Regeln: Die Liste wird von oben nach unten geprüft, die erste passende Regel entscheidet. Neue Spalten Reihenfolge und Frist (bei Newslettern mit Standardfrist). Eine Regel kann mehrere Bedingungen haben, die alle passen müssen, jede in einem eigenen Tab.
- Dialoge haben eine Mindestgröße und rollen bei Bedarf auch waagerecht, statt Inhalte abzuschneiden.

## 0.10.1
- Hilfe in einem eigenen Fenster, das neben Multinado geschoben werden kann, auch während ein Dialog offen ist. Jedes Eingabefeld hat eine Erklärung; die Dialoge „Postfach“ und „Regel bearbeiten“ haben eine eigene Hilfe und zeigen unter dem Formular die Erklärung zum gerade gewählten Feld.
- Alle Meldungen und Rückfragen erscheinen als eigene Multinado-Dialoge mittig über dem Programm.
- Regeln lassen sich direkt in der Liste ein- und ausschalten; neuer Button „Alle einschalten“ bzw. „Alle ausschalten“. Kennzeichen (Labels) werden in der Hilfe erklärt.
- Protokoll zeigt zuerst den letzten Lauf; ältere Einträge lassen sich am Ende nachladen. Das Protokoll kann ausgeschaltet werden, mit Warnung.
- Absturzberichte: Nach einem unerwarteten Fehler fragt Multinado, ob ein anonymer Bericht gesendet werden darf (Bericht vorher sichtbar, Entscheidung merkbar). Einstellung „Jedes Mal fragen“, „Immer senden“ oder „Nie senden“.
- KI-Anbieter: Eingabe von API-Schlüssel (verschlüsselt gespeichert), Modell und Adresse der lokalen KI. Die Anbindung selbst folgt in einer späteren Version.
- Klarere Erklärungen zu den Fristen: Aus dem Papierkorb werden nur Mails gelöscht, die die eingestellte Zeit erreicht haben.
- Info-Seite mit dem kleinzeichen-Logo.

## 0.10.0
- Erste Beta-Version von Multinado.
- Postfächer anlegen, bearbeiten und löschen (IMAP, z. B. Gmail, GMX, Web.de, eigene Domain), mit Verbindungstest. Passwörter werden verschlüsselt nur auf diesem PC gespeichert.
- Mitgelieferte Regeln für Rechnungen, Anwälte, Behörden, Verträge, Newsletter und Spam-Verdacht; eigene Regeln ergänzen, ändern und löschen.
- Probelauf: zeigt für die neuesten Mails, ob sie vorgelegt, aufgehoben oder aussortiert würden. Auf dem Mailserver wird dabei nichts verändert.
- Protokoll aller Einordnungen, Export als CSV.
- Einstellungen für Fristen (Newsletter 3 Tage, Papierkorb 30 Tage) und Abruf.
