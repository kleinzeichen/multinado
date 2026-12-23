-- 0.13.0: KI-Anbindung. Begrenzung je Abruf und Einwilligung (Gruppe „Intern“ erscheint nicht in den Einstellungen).
INSERT INTO einstellung (schluessel, wert, typ, auswahl, gruppe, bezeichnung, hilfe, reihenfolge) VALUES
('ki.max_je_abruf', '200', 'ganzzahl', NULL, 'KI', 'Höchstens so viele Mails je Abruf an die KI',
 'Begrenzt, wie viele Mails ohne passende Regel die KI je Abruf und Postfach einordnet, die neuesten zuerst. Jede Mail wird nur einmal gefragt. So bleiben Kosten und Kontingent beim Anbieter überschaubar; der Rest folgt bei den nächsten Abrufen. 0 schaltet die KI-Einordnung vorübergehend ab.', 45),
('ki.einwilligung', '', 'text', NULL, 'Intern', 'Einwilligung KI',
 'Interner Wert: für welchen KI-Anbieter du der Übermittlung von Absender, Betreff und Textauszug zugestimmt hast.', 10);

UPDATE einstellung SET hilfe = 'Ohne KI arbeiten nur die Regeln. Mit KI ordnet Multinado Mails, auf die keine Regel passt, zusätzlich ein, z. B. eine Rechnung mit ungewöhnlichem Betreff oder ein Rundschreiben gegenüber einer persönlichen Nachricht. Regeln gehen immer vor. Bei Claude, ChatGPT und Gemini gehen dafür Absender, Betreff und die ersten 300 Zeichen des Textes an diesen Anbieter, nach deiner Zustimmung; eine lokale KI (Ollama) bleibt auf diesem PC, sofern sie hier läuft (bei einer Adresse im Netz fragt Multinado ebenfalls nach Zustimmung). Anhänge und ganze Mails werden nie übermittelt.'
 WHERE schluessel = 'ki.anbieter';
UPDATE einstellung SET hilfe = 'Name des KI-Modells beim Anbieter. Leer lassen (empfohlen): Multinado nimmt bei Claude „claude-haiku-5-5“, bei ChatGPT und Gemini das neueste günstige Modell aus der Modellliste deines Kontos, bei Ollama das erste installierte. Nur ausfüllen, wenn du ein bestimmtes Modell nutzen möchtest.'
 WHERE schluessel = 'ki.modell';
