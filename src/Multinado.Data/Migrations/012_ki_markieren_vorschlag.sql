-- 0.15.1: Ohne „KI darf aufräumen“ gilt auch „nur markieren“ der KI nur als Vorschlag; Hilfetext angleichen
UPDATE einstellung SET hilfe = 'Nein (empfohlen): Ordnet die KI eine Mail einer Einordnung zu, die in den Papierkorb führt oder die Mail auf dem Server kennzeichnet, wird das nur als Vorschlag angezeigt; die Mail bleibt unverändert liegen. Ja: Die KI-Einordnung wird wie eine Regel ausgeführt. Regeln gehen der KI immer vor.'
WHERE hilfe LIKE 'Nein (empfohlen): Ordnet die KI eine Mail einer Einordnung zu, die in den Papierkorb führt,%';
