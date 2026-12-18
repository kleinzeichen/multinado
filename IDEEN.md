# Ideen

- Tagesbericht: Zusammenfassung des Tages als Mail an eine selbst gewählte Adresse (wie sendSummary in gmail_cleanup.js).
- Regel „alte Entwürfe löschen“ (deleteOldDrafts in gmail_cleanup.js), standardmäßig aus.
- Regel aus einer Mail heraus anlegen („Absender immer wichtig“, „Absender unerwünscht“).
- Lernhilfe: Multinado schlägt Regeln vor, wenn der Nutzer mehrfach gleich handelt.
- Regel-Sets teilen (Export/Import als Datei).
- Sortieren auf dem Webspace, während der PC aus ist (Notiz vom 2026-12-18, Entscheidung bei Olli):
  - Vorteile: Mails werden rund um die Uhr eingeordnet; Newsletter und Spam verschwinden auch im Urlaub; das Protokoll läge auf dem Server und wäre von jedem Gerät einsehbar.
  - Nachteile: Mail-Passwörter bzw. Zugänge müssten auf dem Webserver liegen (widerspricht „Daten nur lokal“ und erhöht das Risiko bei einem Einbruch in den Webspace); PHP-Cron auf Shared Hosting hat Laufzeit- und Speichergrenzen; zwei Regelwerke (PC und Server) müssten gleich bleiben; DSGVO-Pflichten für Mailinhalte auf fremdem Server; deutlich mehr Wartung.
  - Mittelweg: Nur das Programm auf einem ohnehin laufenden Gerät (z. B. Mini-PC oder NAS) betreiben, Zugänge bleiben im eigenen Netz.
