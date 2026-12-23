-- 0.13.0: Zu welchem KI-Anbieter der gespeicherte API-Schlüssel gehört (ein Schlüssel geht nie an einen anderen Anbieter).
INSERT INTO einstellung (schluessel, wert, typ, auswahl, gruppe, bezeichnung, hilfe, reihenfolge) VALUES
('ki.schluessel_fuer', '', 'text', NULL, 'Intern', 'Schlüssel gehört zu',
 'Interner Wert: der KI-Anbieter, für den der gespeicherte API-Schlüssel eingegeben wurde.', 20);

UPDATE einstellung SET hilfe = 'Ohne KI arbeiten nur die Regeln. Mit KI ordnet Multinado Mails, auf die keine Regel passt, zusätzlich ein, z. B. eine Rechnung mit ungewöhnlichem Betreff oder ein Rundschreiben gegenüber einer persönlichen Nachricht. Regeln gehen immer vor. Bei Claude, ChatGPT und Gemini gehen dafür Absender, Betreff und die ersten 300 Zeichen des Textes sowie die Namen und Beschreibungen deiner Einordnungen an diesen Anbieter, nach deiner Zustimmung; eine lokale KI (Ollama) bleibt auf diesem PC, sofern sie hier läuft (bei einer Adresse im Netz fragt Multinado ebenfalls nach Zustimmung). Anhänge und ganze Mails werden nie übermittelt.'
 WHERE schluessel = 'ki.anbieter';
UPDATE einstellung SET hilfe = 'Der Zugangsschlüssel zu deinem Konto beim KI-Anbieter (bei Anthropic, OpenAI oder Google in der Entwickler-Konsole erzeugen). Achtung: Ein Chat-Abo (z. B. Claude Pro oder ChatGPT Plus) enthält keinen API-Zugang; die Nutzung über API wird beim Anbieter getrennt abgerechnet. Einige Anbieter, z. B. Google Gemini, bieten ein kostenloses Kontingent mit Einschränkungen. Der Schlüssel wird verschlüsselt nur auf diesem PC gespeichert und nur an den Anbieter geschickt, für den du ihn eingegeben hast; wechselst du den Anbieter, gib den passenden Schlüssel ein. Leer lassen, um einen gespeicherten Schlüssel zu behalten.'
 WHERE schluessel = 'ki.api_schluessel';
