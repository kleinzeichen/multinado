namespace Multinado.App;

/// <summary>
/// Hilfetexte je Thema in einfachem Deutsch (Markdown-Kurzform: #, ##, **fett**, - Liste) und Erklärungen je Eingabefeld.
/// Die Feld-Erklärungen sind die einzige Quelle für Hover-Texte in den Dialogen und für den Abschnitt „Felder“ im Hilfefenster.
/// Die Erklärungen der Einstellungen stehen in der Datenbank (Tabelle einstellung, Spalte hilfe).
/// </summary>
public static class HilfeTexte
{
    public static readonly string[] Themen =
        ["Übersicht", "Postfächer", "Postfach bearbeiten", "Regeln", "Regel bearbeiten", "Einordnungen", "Einordnung bearbeiten", "Protokoll", "Einstellungen", "Absturzbericht", "Info"];

    public static readonly IReadOnlyDictionary<string, string> Seiten = new Dictionary<string, string>
    {
        ["Übersicht"] = """
# Übersicht
Multinado räumt deine E-Mail-Postfächer auf. Es sortiert Unerwünschtes aus, lässt Newsletter nach einer Frist verschwinden und zeigt dir das Wichtige zuerst.

## Einlesen
Multinado liest den ganzen Bestand deiner eingeschalteten Postfächer ein, die neuesten Mails zuerst, in Schritten von einigen tausend Mails. Das geschieht kurz nach dem Start und danach automatisch im eingestellten Abstand (Einstellungen, Bereich **Abruf**). Bei großen Postfächern mit über 10 000 Mails dauert das erste Einlesen eine Weile; du kannst in der Zeit normal weiterarbeiten. **Jetzt abrufen** startet sofort, **Abruf anhalten** hält an; Eingelesenes bleibt erhalten. Eingelesen werden nur Absender, Betreff, Datum, ein kurzer Textauszug und Merkmale wie ein Abmeldelink, nie ganze Mails oder Anhänge. Diese Angaben bleiben auf deinem PC.

## Kacheln, Suche und Postfach
Die Kacheln oben zeigen, wie viele Mails jede Einordnung hat. Ein Klick filtert die Liste. **Wichtig offen** zeigt alles, was dir vorgelegt wird und was du noch nicht als erledigt markiert hast. **Ohne Einordnung** zeigt Mails, auf die keine Regel passt: Hier lohnt es sich, Regeln anzulegen. Das Suchfeld sucht in Absender und Betreff; die Auswahl rechts zeigt nur ein Postfach.

## Mail ansehen und Einordnung korrigieren
- **Doppelklick** auf eine Zeile zeigt die ganze Mail als reinen Text, ohne Bilder und ohne Links, die etwas nachladen. Mit **Bilder anzeigen …** kannst du Bilder einblenden, nur für diese Mail, immer für diesen Absender oder immer für seine Domain. Vorher erklärt ein Hinweis, warum Bilder ein Risiko sind: Der Absender erfährt beim Laden meist, dass und wann du die Mail geöffnet hast.
- **Rechtsklick** auf eine Zeile öffnet ein Menü. Dort legst du mit einem Klick fest, wie Mails dieses Absenders oder dieser Absender-Domain künftig eingeordnet werden. Multinado legt dafür eine Regel oben in der Liste an, direkt hinter den Schutzregeln. Sie gilt damit vor allen übrigen Regeln. So lernt Multinado aus deinen Korrekturen. Mit **Eigene Regel aus dieser Mail anlegen …** öffnest du den Regel-Dialog, vorausgefüllt mit dem Absender.
- In der Mail-Ansicht speichert **Mail speichern (.eml) …** die ganze Mail mit Anhängen als Datei, die jedes Mailprogramm öffnet, z. B. für deine Ablage. **Anhänge speichern …** legt die Anhänge in einem Ordner deiner Wahl ab; vorhandene Dateien werden nie überschrieben. Öffne Anhänge nur, wenn du dem Absender vertraust.
- Vorgelegte Mails markierst du per Rechtsklick **als erledigt**. Dann verschwinden sie aus **Wichtig offen**.
- Manche Fälle sind mit Regeln schwer zu trennen, z. B. ein Rundschreiben einer Kanzlei gegenüber einer persönlichen Nachricht derselben Kanzlei. Hier kann eine **KI** als Entscheidungshilfe den Inhalt beurteilen (Einstellungen, Bereich KI).

## Die Spalte Ergebnis
- **wird vorgelegt**: Die Mail ist wichtig, z. B. eine Rechnung oder Post vom Anwalt.
- **in den Papierkorb**: Die Mail ist unerwünscht, oder ihre Frist ist abgelaufen.
- **Papierkorb ab …**: Die Mail bleibt bis zu diesem Tag sichtbar.
- **wird markiert**: Nur zum Ansehen markiert, z. B. Spam-Verdacht.
- **im Papierkorb, gelöscht ab …**: Die Mail liegt im Multinado-Papierkorb und wird an diesem Tag endgültig gelöscht.
- **bleibt**: Die Mail bleibt, wie sie ist.

## Nur Vorschau oder aufräumen
Neue Postfächer stehen auf **Nur Vorschau**: Multinado zeigt dann nur, was es tun würde, und verändert auf dem Mailserver nichts. So kannst du die Regeln in Ruhe prüfen, am besten mit der Kachel **Wird aufgeräumt**. Passt alles, schaltest du unter „Postfächer“ beim Postfach **Nur Vorschau** aus. Ab dann räumt Multinado bei jedem Abruf auf:
- Mails mit dem Ergebnis „in den Papierkorb“ kommen in den Ordner **Multinado-Papierkorb** auf dem Mailserver. Den Ordner siehst du auch in deinem normalen Mailprogramm.
- Dort werden sie nach der Frist aus den Einstellungen (Standard 30 Tage) **endgültig gelöscht**.
- Geschützte und wichtige Mails werden nie automatisch verschoben (nur, wenn du es per Rechtsklick ausdrücklich verlangst). Multinado markiert nichts als gelesen und löscht nie direkt aus dem Posteingang.

## Papierkorb, zurückholen und leeren
Bei Postfächern, die aufräumen, hat der Rechtsklick zusätzlich:
- **Jetzt in den Papierkorb**: verschiebt die gewählten Mails sofort, auch wenn keine Regel das verlangt.
- **Aus dem Papierkorb zurückholen …**: legt die gewählten Mails zurück in den Posteingang. Die Mail selbst bleibt danach im Posteingang („bleibt (von dir zurückgeholt)“). Auf Wunsch legt Multinado zugleich eine Regel an, die auch künftige Mails dieses Absenders behält.

Holst du eine Mail in einem anderen Mailprogramm (z. B. am Handy) aus dem Ordner „Multinado-Papierkorb“ zurück, erkennt Multinado das ebenfalls und räumt sie nicht erneut auf. Ein Kennzeichen **behalten**, das du nachträglich in einem anderen Mailprogramm vergibst, wirkt beim nächsten Abruf, auch für Mails, die schon im Papierkorb liegen: Sie werden dann nie endgültig gelöscht, auch nicht mit **Papierkorb leeren …**.

Mit mehreren markierten Zeilen (Strg- oder Umschalttaste) wirkt der Rechtsklick auf alle. Der Button **Papierkorb leeren …** löscht alles im Multinado-Papierkorb außer geschützten Mails sofort endgültig, nach einer Rückfrage. Das lässt sich nicht rückgängig machen.

**Gmail** kennt statt Ordnern Labels: Eine Mail kann zugleich im Posteingang und im Multinado-Papierkorb liegen. Solche Mails löscht Multinado nicht. Endgültig gelöschte Gmail-Mails landen im Gmail-Papierkorb, den Gmail nach 30 Tagen selbst leert.

Ein Auftrag aus dem Rechtsklick gilt für den nächsten Abruf. Ist das Postfach dabei nicht erreichbar, ausgeschaltet oder auf „Nur Vorschau“, verfällt er mit einem Hinweis in der Statuszeile, damit nicht Stunden später unerwartet etwas geschieht.

## Im Hintergrund
Schließt du das Fenster, läuft Multinado im Infobereich neben der Uhr weiter, ruft ab, räumt auf und meldet neue wichtige Mails (abschaltbar unter Einstellungen, Bereich **Start**). Dort kannst du auch einstellen, dass Multinado mit Windows startet. Über das Symbol im Infobereich öffnest oder beendest du Multinado.
""",
        ["Postfächer"] = """
# Postfächer
Hier trägst du die E-Mail-Konten ein, die Multinado sichten soll. Multinado verbindet sich über **IMAP** mit deinem Anbieter.

## So legst du ein Postfach an
- Klicke auf **Neues Postfach …** und gib deine E-Mail-Adresse ein. Bei bekannten Anbietern (Gmail, GMX, Web.de, T-Online und weitere) trägt Multinado den Server selbst ein.
- Gib das Passwort ein. Viele Anbieter verlangen dafür ein eigenes **App-Passwort**, das du in den Sicherheitseinstellungen deines Mail-Kontos erzeugst. Bei GMX und Web.de musst du IMAP außerdem in den Einstellungen des Postfachs erlauben.
- Mit **Verbindung testen** prüfst du, ob alles stimmt. Danach **Speichern**.
- Die Spalte **Zustand** zeigt, ob der letzte Abruf geklappt hat. Schlägt er fehl (z. B. weil das Passwort geändert wurde), steht hier der Grund; läuft Multinado nur im Infobereich, erscheint einmal ein Hinweis.

## Sicherheit
Das Passwort wird mit der Verschlüsselung von Windows gespeichert. Nur du kannst es auf diesem PC mit deinem Windows-Konto wieder lesen. Es wird nur an den Server deines Mail-Anbieters geschickt, und zwar immer über eine verschlüsselte Verbindung.

## Outlook.com und Microsoft 365
Microsoft erlaubt die Anmeldung mit Passwort für IMAP nicht mehr. Diese Postfächer werden in einer späteren Version unterstützt.
""",
        ["Postfach bearbeiten"] = """
# Postfach bearbeiten
In diesem Fenster legst du ein Postfach an oder änderst es. Fahre mit der Maus über ein Feld, um die Erklärung zu sehen; alle Erklärungen stehen auch unten.
""",
        ["Regeln"] = """
# Regeln
Eine Regel sagt: **Wenn** ein Teil der Mail zu einem Suchbegriff passt, **dann** wird sie so eingeordnet.

## Reihenfolge
Die Liste wird von **oben nach unten** geprüft. Die **erste** passende Regel entscheidet, alle weiteren werden für diese Mail nicht mehr angesehen. Den Platz bestimmt die Zahl in der Spalte **Reihenfolge**: kleinere Zahlen stehen weiter oben. Änderst du die Zahl, rückt die Regel an ihren neuen Platz. Deshalb stehen die Regeln für „behalten“ und wichtige Mails oben, Newsletter und Unerwünschtes weiter unten.

## Mehrere Bedingungen
Eine Regel kann mehrere Bedingungen haben. Dann müssen **alle** passen, z. B. „Absender-Domain endet mit kanzlei.de“ **und** „Mail hat einen Abmeldelink“. Innerhalb einer Bedingung genügt einer der Suchbegriffe.

## Die Einordnungen
Jede Regel ordnet passende Mails einer **Einordnung** zu, z. B. Wichtig, Newsletter oder Unerwünscht. Was mit diesen Mails geschieht (vorlegen, schützen, nach einer Frist oder sofort in den Papierkorb, nur markieren, nichts tun), legst du auf der Seite **Einordnungen** fest. Dort kannst du auch eigene Einordnungen anlegen.

## Listen importieren und Regeln exportieren
**Liste importieren …** übernimmt Absender und Domains aus einer Tabelle (CSV, TXT oder Excel XLSX), z. B. eine Liste aller Mandanten oder aller Werbeabsender. Je Zelle oder Zeile ein Eintrag wie „info@shop.de“ oder „shop.de“; Überschriften und sonstiger Text werden übersprungen. Du wählst die Einordnung, und Multinado legt eine Regel für die Adressen und eine für die Domains an, direkt hinter den Schutzregeln. **Regeln exportieren …** speichert alle Regeln als Excel-Tabelle, etwa zur Durchsicht oder als Sicherung zum Nachschlagen.

## Ein- und ausschalten
Der Haken in der Spalte **Aktiv** schaltet eine Regel direkt in der Liste ein oder aus. Der Button rechts schaltet alle Regeln auf einmal ein oder aus; seine Beschriftung zeigt, was er gerade tun würde.

## Was ist ein Kennzeichen (Label)?
Ein Kennzeichen ist eine Markierung, die eine Mail zusätzlich trägt, z. B. ein **Label** in Gmail oder ein **Schlagwort** in Thunderbird. Du oder dein Mailprogramm vergeben es. Es ist weder Betreff noch Text der Mail. Die mitgelieferte Regel schützt jede Mail, die du mit „behalten“ kennzeichnest.

## Mitgelieferte Regeln
Multinado bringt fertige Regeln für Rechnungen, Anwälte, Behörden, Verträge und Newsletter mit. Du kannst sie ändern, ausschalten oder löschen und beliebig eigene ergänzen.
""",
        ["Regel bearbeiten"] = """
# Regel bearbeiten
In diesem Fenster legst du fest, wann eine Regel greift und was dann passiert. Fahre mit der Maus über ein Feld, um die Erklärung zu sehen; alle Erklärungen stehen auch unten.

## Bedingungen
Jede Bedingung hat einen eigenen Tab. Mit **Bedingung hinzufügen** kommt ein weiterer Tab dazu. Die Regel greift nur, wenn **alle** Bedingungen passen.

## Beispiel
Rundschreiben einer Kanzlei sollen nach 7 Tagen weg, persönliche Post der Kanzlei bleibt wichtig: Bedingung 1 **Absender-Domain** endet mit kanzlei.de, Bedingung 2 **Mail hat einen Abmeldelink**, Einordnung **Newsletter**, Frist 7, Reihenfolge kleiner als die der Regel „Anwalt, Gericht, Behörden“.
""",
        ["Einordnungen"] = """
# Einordnungen
Eine Einordnung ist ein Fach, in das Regeln Mails sortieren. Zu jedem Fach gehört, was mit den Mails geschieht.

## Was passieren kann
- **vorlegen (wichtig)**: Die Mail bleibt im Posteingang und erscheint in der Übersicht unter **Wichtig offen**.
- **schützen (nie anfassen)**: Die Mail wird nie verschoben oder gelöscht, egal was spätere Regeln sagen.
- **nach Frist in den Papierkorb**: Die Mail bleibt so viele Tage nach ihrem Datum sichtbar, dann kommt sie in den Multinado-Papierkorb.
- **sofort in den Papierkorb**: Die Mail kommt beim nächsten Durchgang in den Multinado-Papierkorb.
- **nur markieren**: Die Mail wird nur gekennzeichnet und nie verschoben oder gelöscht. Bei Postfächern, die aufräumen, bekommt sie auf dem Server das Kennzeichen „SpamVerdacht“ (bei Gmail ein Label, sonst ein Schlagwort; erlaubt der Server keine Schlagwörter, ein Fähnchen). So findest du sie in jedem Mailprogramm.
- **nichts tun**: Die Mail bleibt einfach liegen. Nützlich für Ausnahmen.

## Eigene Einordnungen
Mit **Neue Einordnung …** legst du ein eigenes Fach an, z. B. „Vereinspost – nach 14 Tagen in den Papierkorb“. In den Regeln wählst du es dann wie die mitgelieferten aus. Eine Einordnung, die noch von Regeln benutzt wird, kannst du nur löschen, wenn du eine andere als Ersatz wählst.

## Wofür
Die kurze Beschreibung hilft dir beim Wiedererkennen. Ist eine KI eingerichtet, bekommt sie diese Beschreibungen, um unklare Mails dem passenden Fach zuzuordnen. Schreib deshalb hinein, welche Mails gemeint sind.
""",
        ["Einordnung bearbeiten"] = """
# Einordnung bearbeiten
In diesem Fenster legst du den Namen einer Einordnung fest und was mit ihren Mails geschieht. Fahre mit der Maus über ein Feld, um die Erklärung zu sehen; alle Erklärungen stehen auch unten.
""",
        ["Protokoll"] = """
# Protokoll
Das Protokoll zeigt, wie Multinado Mails eingeordnet hat und welche Regel gegriffen hat. Eingetragen wird jede Mail beim ersten Einlesen und danach nur, wenn sich ihre Einordnung oder ihr Ergebnis ändert, z. B. weil eine Frist abgelaufen ist oder du eine Regel geändert hast. **(Vorschau)** bedeutet: Es wurde nur angezeigt, nichts verändert.

## Was wird angezeigt?
Zuerst die Einträge des letzten Abrufs, bei dem sich etwas geändert hat. Mit **Ältere Einträge laden** am Ende der Liste holst du jeweils weitere 500 frühere Einträge dazu.

## Speichern und Leeren
**Als CSV speichern …** schreibt das ganze Protokoll in eine Datei, die du mit Excel oder LibreOffice öffnen kannst. **Protokoll leeren** löscht nur die Einträge in Multinado, nie deine Mails.

## Protokoll ausschalten
In den Einstellungen kannst du das Protokoll abschalten. Wir raten davon ab: Ohne Protokoll lässt sich bei einem Fehler nicht mehr nachvollziehen, warum eine Mail verschoben wurde.
""",
        ["Einstellungen"] = """
# Einstellungen
Alle Einstellungen werden in der Datenbank von Multinado gespeichert. Änderungen gelten nach **Speichern**. Fahre mit der Maus über eine Einstellung oder lies unten die Erklärung zu jedem Feld.

## Speicherort
Ganz unten siehst du, in welchem Ordner Multinado seine Daten speichert. Standard ist „Multinado-Daten“ in deinem Windows-Benutzerordner, getrennt vom Programm. So bleiben die Daten bei Updates und auch bei einer Deinstallation erhalten. Mit **Datenordner ändern …** verlegst du sie, z. B. auf ein anderes Laufwerk: Multinado kopiert die Datenbank, prüft die Kopie und startet neu. Der alte Ordner bleibt unverändert, bis du ihn selbst löschst. Liegt im gewählten Ordner schon eine Multinado-Datenbank, kannst du diese stattdessen verwenden. Netzlaufwerke und Cloud-Ordner sind nicht geeignet.

## KI
Ist ein KI-Anbieter eingestellt, ordnet die KI bei jedem Abruf Mails ein, auf die keine deiner Regeln passt, die neuesten zuerst und höchstens so viele wie eingestellt. Jede Mail wird nur einmal gefragt. Regeln gehen immer vor. In der Übersicht steht hinter solchen Einordnungen „(KI)“. Solange **KI darf aufräumen** auf „Nein“ steht, sind KI-Einordnungen, die in den Papierkorb führen würden, nur Vorschläge („bleibt (KI-Vorschlag: aufräumen)“). Gefällt dir ein Vorschlag, machst du per Rechtsklick eine Regel daraus.

Bei Claude, ChatGPT und Gemini fragt Multinado vor dem ersten Einsatz nach deiner Zustimmung, weil Absender, Betreff und die ersten 300 Zeichen des Textes an den Anbieter gehen. Du brauchst dort ein API-Konto mit Schlüssel (ein Chat-Abo reicht nicht). **KI testen** prüft die Verbindung, ohne Mails zu übermitteln. **KI-Einordnungen zurücksetzen** lässt alle Mails ohne Regel neu einordnen, sinnvoll nach Änderungen an den Einordnungen. Die Beschreibungen der Einordnungen („Wofür“) helfen der KI beim Zuordnen.

## Bilder in Mails
Hier siehst du, für welche Absender und Domains Bilder ohne Nachfrage geladen werden, und kannst Freigaben entfernen.

## Sicherungen
Vor jedem Update, das die Datenbank verändert, legt Multinado im Datenordner unter „daten\sicherung“ eine Kopie an. Die letzten fünf bleiben erhalten.
""",
        ["Absturzbericht"] = """
# Absturzbericht
Stößt Multinado auf einen Programmfehler, fängt es ihn ab, läuft möglichst weiter und öffnet ein Fenster. Dort entscheidest du, ob ein **Absturzbericht** an den Hersteller geschickt wird.

## Was steht im Bericht?
Programmversion, Windows-Version, Zeitpunkt und die technische Fehlerbeschreibung. E-Mail-Adressen und Dateipfade werden vorher entfernt. Inhalte deiner Mails, Passwörter und Zugangsdaten sind nie enthalten. Du kannst den Bericht im Fenster vorher ansehen.

## Fehler im Hintergrund
Fehler, die beim Abruf im Hintergrund oder im Hilfefenster auftreten, legt Multinado nur ab. Beim nächsten Programmstart fragt es einmal, ob diese Berichte gesendet werden dürfen.

## Entscheidung merken
Setzt du den Haken **Entscheidung merken**, fragt Multinado nicht mehr und handelt künftig so wie gewählt. Ändern kannst du das jederzeit in den Einstellungen unter **Absturzberichte**.
""",
        ["Info"] = """
# Info
Hier findest du die Version, den Hersteller, das Impressum und die Datenschutzhinweise. **Versionsverlauf …** zeigt, was sich in jeder Version geändert hat. **Nach Updates suchen** prüft sofort, ob es eine neuere Version gibt.

## Updates
Multinado prüft beim Start selbst, ob eine neue Version bereitliegt. Dann erscheint unten rechts ein Hinweis. Multinado fragt, ob die neue Version installiert werden soll. Sagst du „Später“, startet der Button **Update installieren** unten rechts die Installation jederzeit. Der Fortschritt wird unten in der Fußleiste angezeigt. Danach startet Multinado neu.
""",
    };

    /// <summary>Erklärung je Eingabefeld der Dialoge (Reihenfolge = Reihenfolge im Dialog).</summary>
    public static readonly IReadOnlyDictionary<string, (string Feld, string Text)[]> Felder = new Dictionary<string, (string, string)[]>
    {
        ["Postfach bearbeiten"] =
        [
            ("Name", "Frei wählbare Bezeichnung, z. B. „Privat“ oder „Büro“. Erscheint in den Listen und im Protokoll."),
            ("E-Mail-Adresse", "Die Adresse des Postfachs. Bei bekannten Anbietern trägt Multinado den IMAP-Server danach selbst ein."),
            ("IMAP-Server", "Der Posteingangsserver deines Anbieters, z. B. imap.gmx.net oder imap.gmail.com. Steht in der Hilfe deines Mail-Anbieters unter IMAP."),
            ("Port", "Die Nummer des Zugangs am Server. Fast immer 993 (SSL/TLS); seltener 143 mit STARTTLS."),
            ("Verschlüsselung", "Multinado verbindet sich immer verschlüsselt. Ohne Verschlüsselung könnten Passwort und Mails unterwegs mitgelesen werden; deshalb lässt sich das nicht abschalten."),
            ("Benutzername", "Der Anmeldename beim Mail-Anbieter. Meist die vollständige E-Mail-Adresse."),
            ("Passwort", "Das Passwort oder App-Passwort des Postfachs. Es wird verschlüsselt nur auf diesem PC gespeichert. Beim Bearbeiten leer lassen, um das gespeicherte Passwort zu behalten."),
            ("Postfach sichten", "Ausgeschaltete Postfächer bleiben gespeichert, werden aber beim Abruf übersprungen."),
            ("Nur Vorschau", "Eingeschaltet (Standard): Multinado zeigt nur an, was es tun würde, und verändert auf dem Mailserver nichts. Ausgeschaltet: Multinado räumt auf, verschiebt also Mails, die nach deinen Regeln aufgeräumt werden, in den Ordner „Multinado-Papierkorb“ und löscht sie dort nach der eingestellten Frist endgültig. Vor dem Ausschalten zeigt Multinado, wie viele Mails das sofort beträfe."),
        ],
        ["Einordnung bearbeiten"] =
        [
            ("Name", "Kurzer Name des Fachs, z. B. „Vereinspost“. Erscheint in den Regeln, in den Kacheln der Übersicht und im Protokoll."),
            ("Was passiert", "Was mit Mails dieser Einordnung geschieht: vorlegen, schützen, nach Frist oder sofort in den Papierkorb, nur markieren oder nichts tun. Siehe Hilfe „Einordnungen“."),
            ("Frist (Tage)", "Nur bei „nach Frist in den Papierkorb“: so viele Tage nach dem Datum der Mail bleibt die Mail sichtbar. Eine Regel kann eine eigene Frist haben, die dann Vorrang hat."),
            ("Reihenfolge", "Platz in den Auswahllisten und Kacheln. Kleinere Zahlen stehen weiter vorn. Auf die Wirkung der Regeln hat das keinen Einfluss."),
            ("Wofür", "Welche Mails gemeint sind, in einem Satz. Hilft dir beim Wiedererkennen und der KI beim Zuordnen unklarer Mails."),
        ],
        ["Regel bearbeiten"] =
        [
            ("Name", "Kurze Beschreibung, damit du die Regel in der Liste und im Protokoll wiedererkennst."),
            ("Bedingungen", "Eine Regel kann mehrere Bedingungen haben, jede in einem eigenen Tab. Die Regel greift nur, wenn alle Bedingungen passen (UND). Mehrere Suchbegriffe innerhalb einer Bedingung genügen dagegen einzeln (ODER)."),
            ("Prüfen", "Welcher Teil der Mail angesehen wird: Absender (ganze Adresse), Absender-Domain (der Teil hinter dem @, z. B. bank.de), Betreff, Text der Mail (die ersten 500 Zeichen), Kennzeichen (Label, siehe Hilfe „Regeln“), ob die Mail einen Abmeldelink hat oder ob sie im Spam-Ordner liegt."),
            ("Vergleich", "Wie der Suchbegriff passen muss: „enthält“ findet ihn irgendwo, „ist genau“ verlangt völlige Gleichheit, „beginnt mit“ und „endet mit“ prüfen Anfang und Ende. Bei Domains trifft „endet mit bank.de“ auch post.bank.de, aber nicht meinebank.de. Groß- und Kleinschreibung spielt keine Rolle."),
            ("Suchbegriffe", "Ein Begriff pro Zeile. Die Regel greift, sobald einer davon passt. Beim Abmeldelink sind keine Begriffe nötig; beim Spam-Ordner sind es die Domains bekannter Absender."),
            ("Einordnung", "In welches Fach passende Mails kommen. Was dann geschieht, steht hinter dem Namen, z. B. „Newsletter – nach 3 Tagen in den Papierkorb“. Die Liste bearbeitest du auf der Seite „Einordnungen“."),
            ("Eigene Frist (Tage)", "Nur bei Einordnungen mit Frist: so viele Tage nach dem Datum der Mail bleibt die Mail sichtbar. Leer lassen, dann gilt die Frist der Einordnung."),
            ("Reihenfolge", "Platz der Regel in der Liste. Die Liste wird von oben nach unten geprüft, die erste passende Regel entscheidet. Kleinere Zahlen stehen weiter oben. Neue Regeln stehen zunächst am Ende; soll eine Regel auch Newsletter oder Unerwünschtes übersteuern, gib ihr eine kleinere Zahl als diesen Regeln. Tipp: in Zehnerschritten nummerieren, dann passt später eine Regel dazwischen."),
            ("Regel ist eingeschaltet", "Ausgeschaltete Regeln bleiben gespeichert, werden aber nicht angewendet."),
        ],
    };

    // Erklärungen der Einordnungs-Felder stehen unten in Felder["Einordnung bearbeiten"]
    public static string Feld(string thema, string feld) =>
        Felder.TryGetValue(thema, out var l) ? l.FirstOrDefault(x => x.Feld == feld).Text ?? "" : "";
}
