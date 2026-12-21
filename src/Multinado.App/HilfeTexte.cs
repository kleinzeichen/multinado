namespace Multinado.App;

/// <summary>
/// Hilfetexte je Thema in einfachem Deutsch (Markdown-Kurzform: #, ##, **fett**, - Liste) und Erklärungen je Eingabefeld.
/// Die Feld-Erklärungen sind die einzige Quelle für Hover-Texte in den Dialogen und für den Abschnitt „Felder“ im Hilfefenster.
/// Die Erklärungen der Einstellungen stehen in der Datenbank (Tabelle einstellung, Spalte hilfe).
/// </summary>
public static class HilfeTexte
{
    public static readonly string[] Themen =
        ["Übersicht", "Postfächer", "Postfach bearbeiten", "Regeln", "Regel bearbeiten", "Protokoll", "Einstellungen", "Absturzbericht", "Info"];

    public static readonly IReadOnlyDictionary<string, string> Seiten = new Dictionary<string, string>
    {
        ["Übersicht"] = """
# Übersicht
Multinado räumt deine E-Mail-Postfächer auf. Es sortiert Unerwünschtes aus, lässt Newsletter nach einer Frist verschwinden und zeigt dir das Wichtige zuerst.

## Probelauf
Der Button **Probelauf starten** liest die neuesten Mails aus allen eingeschalteten Postfächern und zeigt in der Tabelle, was Multinado mit jeder Mail tun würde. Wie viele Mails je Postfach gelesen werden, stellst du in den Einstellungen unter **Abruf** ein; Posteingang und Spam-Ordner zählen dabei zusammen. Mit **Weitere Mails laden** holst du die nächsten älteren Mails dazu, so oft du willst. Die Liste bleibt erhalten, bis du einen neuen Probelauf startest.

## Mail ansehen und Einordnung korrigieren
- **Doppelklick** auf eine Zeile zeigt die ganze Mail als reinen Text, ohne Bilder und ohne Links, die etwas nachladen. Mit **Bilder anzeigen …** kannst du Bilder einblenden, nur für diese Mail, immer für diesen Absender oder immer für seine Domain. Vorher erklärt ein Hinweis, warum Bilder ein Risiko sind: Der Absender erfährt beim Laden meist, dass und wann du die Mail geöffnet hast.
- **Rechtsklick** auf eine Zeile öffnet ein Menü. Dort legst du mit einem Klick fest, wie Mails dieses Absenders oder dieser Absender-Domain künftig eingeordnet werden. Multinado legt dafür eine Regel oben in der Liste an, direkt hinter den Schutzregeln am Anfang der Liste. Sie gilt damit vor allen übrigen Regeln. So lernt Multinado aus deinen Korrekturen.
- Manche Fälle sind mit Regeln schwer zu trennen, z. B. ein Rundschreiben einer Kanzlei gegenüber einer persönlichen Nachricht derselben Kanzlei. Hier kann später eine **KI** als Entscheidungshilfe den Inhalt beurteilen (Einstellungen, Bereich KI).
- **wird vorgelegt**: Die Mail ist wichtig, z. B. eine Rechnung oder Post vom Anwalt.
- **in den Papierkorb**: Die Mail ist unerwünscht oder ein Newsletter, dessen Frist abgelaufen ist.
- **Papierkorb ab …**: Ein Newsletter, der bis zu diesem Tag sichtbar bleibt.
- **als Spam-Verdacht markieren**: Liegt im Spam-Ordner, kommt aber von einem bekannten Dienst. Bitte selbst ansehen.
- **bleibt**: Keine Regel passt, die Mail bleibt wie sie ist.

## Wichtig in dieser Beta-Version
Multinado verändert noch nichts auf dem Mailserver. Es wird nichts verschoben, gelöscht oder als gelesen markiert. So kannst du die Regeln in Ruhe prüfen.
""",
        ["Postfächer"] = """
# Postfächer
Hier trägst du die E-Mail-Konten ein, die Multinado sichten soll. Multinado verbindet sich über **IMAP** mit deinem Anbieter.

## So legst du ein Postfach an
- Klicke auf **Neues Postfach …** und gib deine E-Mail-Adresse ein. Bei bekannten Anbietern (Gmail, GMX, Web.de, T-Online und weitere) trägt Multinado den Server selbst ein.
- Gib das Passwort ein. Viele Anbieter verlangen dafür ein eigenes **App-Passwort**, das du in den Sicherheitseinstellungen deines Mail-Kontos erzeugst. Bei GMX und Web.de musst du IMAP außerdem in den Einstellungen des Postfachs erlauben.
- Mit **Verbindung testen** prüfst du, ob alles stimmt. Danach **Speichern**.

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
- **Wichtig**: Die Mail wird dir vorgelegt und bleibt im Posteingang.
- **Geschützt**: Die Mail wird nie angefasst.
- **Newsletter**: Die Mail bleibt einige Tage sichtbar und kommt dann in den Multinado-Papierkorb.
- **Unerwünscht**: Die Mail kommt sofort in den Multinado-Papierkorb.
- **Spam-Verdacht**: Nur markieren, nie löschen.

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
        ["Protokoll"] = """
# Protokoll
Das Protokoll zeigt, wie Multinado jede angesehene Mail eingeordnet hat und welche Regel gegriffen hat. **(Vorschau)** bedeutet: Es wurde nur angezeigt, nichts verändert.

## Was wird angezeigt?
Zuerst die Einträge des letzten Laufs. Mit **Ältere Einträge laden** am Ende der Liste holst du jeweils weitere 500 frühere Einträge dazu.

## Speichern und Leeren
**Als CSV speichern …** schreibt das ganze Protokoll in eine Datei, die du mit Excel oder LibreOffice öffnen kannst. **Protokoll leeren** löscht nur die Einträge in Multinado, nie deine Mails.

## Protokoll ausschalten
In den Einstellungen kannst du das Protokoll abschalten. Wir raten davon ab: Ohne Protokoll lässt sich bei einem Fehler nicht mehr nachvollziehen, warum eine Mail verschoben wurde.
""",
        ["Einstellungen"] = """
# Einstellungen
Alle Einstellungen werden in der Datenbank von Multinado gespeichert. Änderungen gelten nach **Speichern**. Fahre mit der Maus über eine Einstellung oder lies unten die Erklärung zu jedem Feld.
""",
        ["Absturzbericht"] = """
# Absturzbericht
Stößt Multinado auf einen Programmfehler, fängt es ihn ab, läuft möglichst weiter und öffnet ein Fenster. Dort entscheidest du, ob ein **Absturzbericht** an den Hersteller geschickt wird.

## Was steht im Bericht?
Programmversion, Windows-Version, Zeitpunkt und die technische Fehlerbeschreibung. E-Mail-Adressen und Dateipfade werden vorher entfernt. Inhalte deiner Mails, Passwörter und Zugangsdaten sind nie enthalten. Du kannst den Bericht im Fenster vorher ansehen.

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
            ("Postfach sichten", "Ausgeschaltete Postfächer bleiben gespeichert, werden aber beim Probelauf übersprungen."),
            ("Nur Vorschau", "Im Vorschau-Modus zeigt Multinado nur an, was es tun würde, und verändert nichts. In dieser Beta-Version ist das immer eingeschaltet."),
        ],
        ["Regel bearbeiten"] =
        [
            ("Name", "Kurze Beschreibung, damit du die Regel in der Liste und im Protokoll wiedererkennst."),
            ("Bedingungen", "Eine Regel kann mehrere Bedingungen haben, jede in einem eigenen Tab. Die Regel greift nur, wenn alle Bedingungen passen (UND). Mehrere Suchbegriffe innerhalb einer Bedingung genügen dagegen einzeln (ODER)."),
            ("Prüfen", "Welcher Teil der Mail angesehen wird: Absender (ganze Adresse), Absender-Domain (der Teil hinter dem @, z. B. bank.de), Betreff, Text der Mail (die ersten 500 Zeichen), Kennzeichen (Label, siehe Hilfe „Regeln“), ob die Mail einen Abmeldelink hat oder ob sie im Spam-Ordner liegt."),
            ("Vergleich", "Wie der Suchbegriff passen muss: „enthält“ findet ihn irgendwo, „ist genau“ verlangt völlige Gleichheit, „beginnt mit“ und „endet mit“ prüfen Anfang und Ende. Bei Domains trifft „endet mit bank.de“ auch post.bank.de, aber nicht meinebank.de. Groß- und Kleinschreibung spielt keine Rolle."),
            ("Suchbegriffe", "Ein Begriff pro Zeile. Die Regel greift, sobald einer davon passt. Beim Abmeldelink sind keine Begriffe nötig; beim Spam-Ordner sind es die Domains bekannter Absender."),
            ("Einordnung", "Was mit passenden Mails geschehen soll: Wichtig (vorlegen), Geschützt (nie anfassen), Newsletter (nach Frist in den Papierkorb), Unerwünscht (sofort in den Papierkorb), Spam-Verdacht (nur markieren)."),
            ("Eigene Frist (Tage)", "Nur bei Newslettern: so viele Tage nach dem Eingang bleibt die Mail sichtbar. Leer lassen, dann gilt die Frist aus den Einstellungen."),
            ("Reihenfolge", "Platz der Regel in der Liste. Die Liste wird von oben nach unten geprüft, die erste passende Regel entscheidet. Kleinere Zahlen stehen weiter oben. Neue Regeln stehen zunächst am Ende; soll eine Regel auch Newsletter oder Unerwünschtes übersteuern, gib ihr eine kleinere Zahl als diesen Regeln. Tipp: in Zehnerschritten nummerieren, dann passt später eine Regel dazwischen."),
            ("Regel ist eingeschaltet", "Ausgeschaltete Regeln bleiben gespeichert, werden aber nicht angewendet."),
        ],
    };

    public static string Feld(string thema, string feld) =>
        Felder.TryGetValue(thema, out var l) ? l.FirstOrDefault(x => x.Feld == feld).Text ?? "" : "";
}
