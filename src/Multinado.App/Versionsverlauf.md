# Versionsverlauf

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
