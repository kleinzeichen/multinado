# Versionsverlauf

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
