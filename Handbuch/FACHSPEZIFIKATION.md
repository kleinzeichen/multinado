# Fachspezifikation Multinado

Stand 2026-12-23 · Version 0.15.1 · Herausgeber kleinzeichen
Status: **Entwurf zur Freigabe.** Mit „Annahme“ markierte Punkte stammen aus den Klärfragen vom 2026-12-17 und sind von Olli noch nicht bestätigt. Fachliche Entscheidungen werden unten mit Datum festgehalten; bei Widerspruch gilt die jüngere.

## 1. Zweck
Multinado ist ein Windows-Programm, das beliebig viele E-Mail-Postfächer regelmäßig sichtet, jede Mail einordnet und danach behandelt:
- Unerwünschtes sofort in einen Papierkorbordner.
- Newsletter und Werbung nach einer Frist (Standard 3 Tage) in den Papierkorbordner.
- Den Papierkorbordner nach einer Frist (Standard 30 Tage) auf dem Mailserver endgültig leeren.
- Wichtiges (Anwalt, Rechnungen, Behörden, Verträge, selbst gewählte Absender) dem Nutzer vorlegen.

Grundlage der Filterlogik ist das Vorläufer-Skript `gmail_cleanup.js` (Google Apps Script), verallgemeinert auf alle IMAP-Postfächer.

## 2. Zielgruppe
Selbstständige, kleine Büros und Vereine, Privatpersonen mit vollen Postfächern. Laien ohne IT-Kenntnisse: Einfachheit vor Funktionsvielfalt, Hilfe in einfachem Deutsch. (Annahme 1)

## 3. Begriffe
| Begriff | Bedeutung |
|---|---|
| Postfach | Ein E-Mail-Konto mit IMAP-Zugang |
| Regel | Wenn ein Teil der Mail zu Suchbegriffen passt, dann Einordnung |
| Einordnung | Fach mit Behandlung und Frist; eigene, bearbeitbare Liste (ab 0.11.0), Vorlagen: Geschützt, Wichtig, Spam-Verdacht, Unerwünscht, Newsletter, Behalten |
| Multinado-Papierkorb | IMAP-Ordner „Multinado-Papierkorb“ im jeweiligen Postfach (umkehrbar, der Nutzer sieht ihn in jedem Mailprogramm) |
| Vorschau | Modus, in dem nur angezeigt und protokolliert, aber auf dem Server nichts verändert wird |
| Probelauf | Einmaliges Ansehen der neuesten Mails im Vorschau-Modus |

## 4. Einordnung und Vorrang
Jede aktive Regel hat eine oder mehrere Bedingungen, die alle passen müssen (UND); die Suchbegriffe innerhalb einer Bedingung genügen einzeln (ODER). Jede Bedingung prüft ein Feld: Absender, Absender-Domain, Betreff, Textauszug, Kennzeichen (IMAP-Keyword bzw. Gmail-Label), Abmeldelink (Kopfzeile List-Unsubscribe) oder Spam-Ordner. Vergleiche: enthält, ist genau, beginnt mit, endet mit; immer ohne Groß-/Kleinschreibung. „Endet mit“ bei Domains trifft nur ganze Domainteile (bank.de trifft post.bank.de, nicht meinebank.de).

Die Regelliste wird **von oben nach unten** geprüft (kleinste Reihenfolge-Nummer zuerst); die **erste** passende Regel entscheidet (ab 0.10.2, Entscheidung Olli 2026-12-18). Die Vorlagen sind so nummeriert, dass Schutz und Wichtiges (10–40) vor Spam-Verdacht, Newsletter und Unerwünschtem stehen. Korrekturen aus dem Probelauf („Absender/Domain künftig als …“) legen eine Regel direkt hinter den Schutzregeln an und gehen damit allen anderen vor.

| Einordnung | Aktion |
|---|---|
| Wichtig | vorlegen, Mail bleibt im Posteingang |
| Geschützt | nie verschieben oder löschen |
| Newsletter | bis Datum + Frist sichtbar, dann in den Multinado-Papierkorb (Regelfrist vor Standardfrist) |
| Unerwünscht | sofort in den Multinado-Papierkorb |
| Spam-Verdacht | im Spam-Ordner, aber von bekannter Domain: nur markieren, nie löschen |
| Normal | nichts tun |

Endgültiges Löschen: Mails im Multinado-Papierkorb werden gelöscht, wenn Verschiebedatum + Papierkorbfrist erreicht ist; Frist 0 = nie automatisch.

## 5. Mitgelieferte Filtervorlagen (Seed, änderbar und löschbar)
1. Kennzeichen „behalten“ schützt (aus gmail_cleanup.js).
2. Rechnungen und Zahlungen (Betreff: Rechnung, Mahnung, Zahlungserinnerung, Lastschrift, Kontoauszug) → Wichtig.
3. Anwalt, Gericht, Behörden (Rechtsanwalt, Kanzlei, Gericht, Aktenzeichen, Finanzamt, Steuerbescheid, Bescheid, Behörde) → Wichtig.
4. Verträge und Kündigungen → Wichtig.
5. Spam von bekannten Diensten (Google, Facebook, Amazon, PayPal, Apple, Microsoft, LinkedIn, Xing, Dropbox) → Spam-Verdacht (aus gmail_cleanup.js).
6. Newsletter mit Abmeldelink → Newsletter.
7. Newsletter-Begriffe im Text (unsubscribe, abmelden, newsletter, abbestellen) → Newsletter (aus gmail_cleanup.js).

Nicht übernommen, weil persönlich: Schutz für „ranger/royal rangers/rrcenter.de“, Sonderregel Geburtstage rrcenter.de nach 4 Tagen, „mingle“-Mails, Löschen alter Entwürfe, Tagesbericht per Mail. Olli kann diese als eigene Regeln anlegen; Sonderfristen je Regel sind möglich. Entwürfe-Löschen und Tagesbericht stehen in IDEEN.md.

## 6. Funktionen und Stand
| Funktion | Stand |
|---|---|
| Postfächer anlegen/bearbeiten/löschen, Anbieter-Vorschlag für IMAP-Server, Verbindungstest | 0.10.0 |
| Regeln anlegen/bearbeiten/löschen/abschalten, Vorlagen | 0.10.0 |
| Probelauf (liest neueste Mails aus Posteingang und Spam-Ordner, nur lesend) | 0.10.0 |
| Protokoll, Export CSV | 0.10.0 |
| Protokoll je Lauf, ältere Einträge nachladen, abschaltbar mit Warnung | 0.10.1 |
| Hilfefenster (eigener Thread, neben der App nutzbar), Erklärung je Eingabefeld, Dialog-Hilfe | 0.10.1 |
| Eigene Meldungsdialoge statt Windows-MessageBox | 0.10.1 |
| Regeln in der Liste ein-/ausschalten, „Alle ein/aus“ | 0.10.1 |
| Abruf-Grenze gilt für Posteingang und Spam-Ordner zusammen; Probelauf lädt auf Wunsch weitere ältere Mails (UID-Stand je Ordner) | 0.10.2 |
| Übersicht bleibt beim Seitenwechsel erhalten; Einzelabruf je Postfach (Rechtsklick/Doppelklick) | 0.10.2 |
| Mail-Ansicht als reiner Text; Bilder nur nach Warnung für Mail, Absender oder Domain (WebView2, Skripte aus, keine Navigation) | 0.10.2 |
| Korrektur im Probelauf per Rechtsklick → Absender-/Domain-Regel ganz oben | 0.10.2 |
| Regeln mit mehreren UND-Bedingungen (Tabs), Spalten Reihenfolge und Frist, erste passende Regel gewinnt | 0.10.2 |
| Updates: automatische Prüfung (Start, alle 4 h), Hinweis und Fortschritt in der Fußleiste, Button „Nach Updates suchen“ | 0.10.2 |
| Absturzberichte: Abfrage nach Fehler, Modus Fragen/Immer/Nie, Postausgang lokal | 0.10.1 (Server-Skript offen) |
| KI-Zugangsdaten (API-Schlüssel DPAPI, Modell, Ollama-Adresse) | 0.10.1 |
| Einordnungen als eigene Liste; lokaler Mailbestand, ganzer Bestand schrittweise (2000 je Schritt); Übersicht mit Kacheln, Suche, Postfachfilter; Speicherort wählbar, Sicherung vor Updates | 0.11.0 |
| Einstellungen in der DB (Fristen, Abruf, Start, KI, Fehlerberichte) | 0.10.0 |
| Ausführen: Verschieben in Multinado-Papierkorb, endgültiges Löschen nach Frist je Mail, Zurückholen, Button „Papierkorb leeren“, je Postfach scharf schaltbar (Gmail: nur Mails ohne weitere Labels) | 0.12.0 (nur mit Testpostfach geprüft) |
| Spam-Verdacht auf dem Server kennzeichnen (Keyword/Gmail-Label „SpamVerdacht“, sonst Fähnchen) | 0.14.0 |
| Nachträglich gesetzte Kennzeichen wirken (auch im Papierkorb); im anderen Mailprogramm zurückgeholte Mails bleiben | 0.15.0 |
| KI ohne Aufräum-Erlaubnis kennzeichnet nichts; eindeutige Postfachnamen; robustes Einlesen | 0.15.1 |
| Hintergrundbetrieb im Infobereich, Abruf alle n Minuten, Start mit Windows, nur ein Programmfenster (Annahme 7) | 0.12.0 |
| Liste „Wichtig offen“, Hinweis im Infobereich bei neuen wichtigen Mails | 0.11.0/0.12.0 |
| KI-Anbindung (Claude, ChatGPT, Gemini, lokale KI über Ollama) für Mails ohne passende Regel, mit Zustimmung (Annahme 4) | 0.13.0 |
| OAuth für Gmail und Microsoft 365/Outlook.com (Annahme 3) | geplant |
| Import Absender-/Domainlisten CSV/TXT/XLSX, Export Regeln XLSX, Mail als EML und Anhänge speichern (Annahme 8) | 0.14.0 |
| Testzeitraum, Fehlerberichte (Opt-in), Kauf per Token-Datei | geplant (Regelwerk) |

## 7. Sicherheit und Datenschutz (Risikoprofil hoch, Annahme 5)
- Alle Daten nur lokal (SQLite unter %LOCALAPPDATA%\Multinado-Daten\daten, Ort wählbar; bootstrap.json unter %APPDATA%\Multinado). Keine Cloud, kein Server des Herstellers für Mailinhalte.
- Passwörter per Windows-DPAPI (aktueller Windows-Benutzer, mit Zusatzentropie) verschlüsselt; nur an den IMAP-Server des Anbieters gesendet; Verbindung immer verschlüsselt (SSL/TLS bzw. STARTTLS).
- Lesen immer nur lesend (`FolderAccess.ReadOnly`, kein Setzen von „gelesen“); schreibend nur für Verschieben, Kennzeichnen und Löschen bei Postfächern, die aufräumen.
- Löschsicherheit (Annahme 6): zuerst nur Verschieben in den Multinado-Papierkorb (umkehrbar); endgültiges Löschen erst nach Frist. Neue Postfächer starten im Vorschau-Modus und müssen bewusst scharf geschaltet werden.
- KI nur nach ausdrücklicher Zustimmung je Anbieter (auch für Ollama außerhalb dieses PCs); übertragen werden höchstens Absender, Betreff, ein auf 300 Zeichen gekürzter Textauszug sowie Namen und Beschreibungen der Einordnungen.
- Absturzberichte (Programmfehler, keine Mails): Standard „Jedes Mal fragen“; Bericht wird vor dem Senden gezeigt, E-Mail-Adressen und Dateipfade werden entfernt; Ablage <Datenordner>\logs\absturz (Standard %LOCALAPPDATA%\Multinado-Daten), Versand nur per POST an {basisUrl}/api/fehler.php; bis das Server-Skript antwortet, bleibt er im Postausgang.
- KI-API-Schlüssel per DPAPI verschlüsselt in der DB (Typ „geheim“).
- Papierkorb: automatisch gelöscht werden nur Mails, die die Frist erreicht haben; den ganzen Papierkorb leert nur der Nutzer per Button.
- Protokoll speichert Absender und Betreff (für Nachvollziehbarkeit), keine Mailtexte; Nutzer kann es leeren.
- CSV-Export schützt vor Formel-Injektion.

## 8. Technik
C#/.NET 10/WPF, x64, self-contained, Windows 10+. Projekte: Multinado.Domain (Regelwerk, rein, getestet), .Data (SQLite, Migrationen 001–012), .Mail (IMAP über MailKit), .Import, .Export, .App (WPF; Mail-Ansicht mit Bildern über Microsoft Edge WebView2, Skripte aus, nur Bilder werden nachgeladen), .Tests (xUnit). Installer/Updates: Velopack, Setup `Multinado-win-Setup.exe`, Verknüpfungen Desktop und Startmenü. Update-Prüfung gegen https://multinado.email/releases/.

## 9. Offene Entscheidungen
- Preismodell offen (Annahme 9).
- Code-Signierung offen.
- Rechtliche Prüfung des Datenschutztextes.

## 10. Entscheidungen von Olli
- 2026-12-17: Repo kleinzeichen/multinado wird weiterverwendet, kein lokales .git, Push über temporären Ordner.
- 2026-12-17: gmail_cleanup.js ist fachliche Basis.
- 2026-12-17: Programm-Icon aus „Multinado Basis Icon“ (16/32/48/256 px, Medien\).
- 2026-12-18: Fachspezifikation als Entwurf freigegeben (Annahmen 1–9 gelten, spätere Anpassungen möglich).
- 2026-12-18: Programm-Icon freigegeben; Wortmarke „Multi“ weiß + „nado“ neongrün freigegeben. Keine Markeneintragung vorerst.
- 2026-12-18: Startbanner 2,0 s statt 1,5 s (ab nächstem Build).
- 2026-12-18: Domain multinado.email (basisUrl); Webseite und Domains sind Aufgabe des Webseiten-Projekts.
- 2026-12-18: Keine Windows-MessageBox, immer eigene Dialoge im App-Look, mittig über der App.
- 2026-12-18: Hilfe als eigenes, verschiebbares Fenster; Hilfe für jedes Eingabefeld; Dialoge mit eigener Hilfe.
- 2026-12-18: Papierkorb-Frist gilt je Mail; ganzen Papierkorb leeren nur per Button des Nutzers.
- 2026-12-18: Protokoll abschaltbar mit Warnung; Anzeige letzter Lauf plus Nachladen.
- 2026-12-18: Absturzberichte mit Abfragefenster nach dem Fehler.
- 2026-12-18: Während der Beta kein Opus als Modell (auch nicht für Subagenten und Prüfungen), außer auf ausdrückliche Anforderung oder beim Verlassen der Beta.
- 2026-12-18: Regeln: Liste oben zuerst, unten zuletzt (erste passende Regel gewinnt); bearbeitete Regel rückt an ihren Platz; mehrere UND-Bedingungen in Tabs; Spalten Frist und Reihenfolge.
- 2026-12-18: Abruf-Grenze muss exakt gelten; Probelauf soll weitere Mails nachladen können. Mail-Ansicht nur Text, Bilder optional mit Warnung (Mail/Absender/Domain).
- 2026-12-18: Updates wie in Talerwabe (Hinweis Fußleiste, Dialog, Fortschrittsbalken) plus „Nach Updates suchen“ auf der Info-Seite.
