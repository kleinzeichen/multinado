namespace Multinado.App;

/// <summary>Hilfetexte je Seite in einfachem Deutsch (Markdown-Kurzform: #, ##, **fett**, - Liste).</summary>
public static class HilfeTexte
{
    public static readonly IReadOnlyDictionary<string, string> Seiten = new Dictionary<string, string>
    {
        ["Übersicht"] = """
# Hilfe: Übersicht
Multinado räumt deine E-Mail-Postfächer auf. Es sortiert Unerwünschtes aus, lässt Newsletter nach einer Frist verschwinden und zeigt dir das Wichtige zuerst.

## Probelauf
Der Button **Probelauf starten** liest die neuesten Mails aus allen eingeschalteten Postfächern und zeigt in der Tabelle, was Multinado mit jeder Mail tun würde.
- **wird vorgelegt**: Die Mail ist wichtig, z. B. eine Rechnung oder Post vom Anwalt.
- **in den Papierkorb**: Die Mail ist unerwünscht oder ein Newsletter, dessen Frist abgelaufen ist.
- **Papierkorb ab …**: Ein Newsletter, der bis zu diesem Tag sichtbar bleibt.
- **als Spam-Verdacht markieren**: Liegt im Spam-Ordner, kommt aber von einem bekannten Dienst. Bitte selbst ansehen.
- **bleibt**: Keine Regel passt, die Mail bleibt wie sie ist.

## Wichtig in dieser Beta-Version
Multinado verändert noch nichts auf dem Mailserver. Es wird nichts verschoben, gelöscht oder als gelesen markiert. So kannst du die Regeln in Ruhe prüfen.
""",
        ["Postfächer"] = """
# Hilfe: Postfächer
Hier trägst du die E-Mail-Konten ein, die Multinado sichten soll. Multinado verbindet sich über **IMAP** mit deinem Anbieter.

## So legst du ein Postfach an
- Klicke auf **Neues Postfach …** und gib deine E-Mail-Adresse ein. Bei bekannten Anbietern (Gmail, GMX, Web.de, T-Online und weitere) trägt Multinado den Server selbst ein.
- Gib das Passwort ein. Viele Anbieter verlangen dafür ein eigenes **App-Passwort**, das du in den Sicherheitseinstellungen deines Mail-Kontos erzeugst. Bei GMX und Web.de musst du IMAP außerdem in den Einstellungen des Postfachs erlauben.
- Mit **Verbindung testen** prüfst du, ob alles stimmt. Danach **Speichern**.

## Sicherheit
Das Passwort wird mit der Verschlüsselung von Windows gespeichert. Nur du kannst es auf diesem PC mit deinem Windows-Konto wieder lesen. Es wird nur an den Server deines Mail-Anbieters geschickt.

## Outlook.com und Microsoft 365
Microsoft erlaubt die Anmeldung mit Passwort für IMAP nicht mehr. Diese Postfächer werden in einer späteren Version unterstützt.
""",
        ["Regeln"] = """
# Hilfe: Regeln
Eine Regel sagt: **Wenn** ein Teil der Mail zu einem Suchbegriff passt, **dann** wird sie so eingeordnet.

## Die Einordnungen
- **Wichtig**: Die Mail wird dir vorgelegt und bleibt im Posteingang.
- **Geschützt**: Die Mail wird nie angefasst, egal welche andere Regel passt.
- **Newsletter**: Die Mail bleibt einige Tage sichtbar und kommt dann in den Multinado-Papierkorb.
- **Unerwünscht**: Die Mail kommt sofort in den Multinado-Papierkorb.
- **Spam-Verdacht**: Nur markieren, nie löschen.

## Wenn mehrere Regeln passen
Dann gewinnt die stärkere Einordnung in dieser Reihenfolge: Geschützt, Wichtig, Spam-Verdacht, Unerwünscht, Newsletter. Eine Rechnung mit Abmeldelink ist also wichtig und kein Newsletter.

## Mitgelieferte Regeln
Multinado bringt fertige Regeln für Rechnungen, Anwälte, Behörden, Verträge und Newsletter mit. Du kannst sie ändern, ausschalten oder löschen und beliebig eigene ergänzen.
""",
        ["Protokoll"] = """
# Hilfe: Protokoll
Das Protokoll zeigt jede Mail, die Multinado angesehen hat, mit ihrer Einordnung und der Regel, die gegriffen hat. **(Vorschau)** bedeutet: Es wurde nur angezeigt, nichts verändert.

Mit **Als CSV speichern …** erhältst du eine Datei, die du z. B. mit Excel oder LibreOffice öffnen kannst. **Protokoll leeren** löscht nur die Einträge in Multinado, nie deine Mails.
""",
        ["Einstellungen"] = """
# Hilfe: Einstellungen
Alle Einstellungen werden in der Datenbank von Multinado gespeichert. Fahre mit der Maus über eine Einstellung, um eine Erklärung zu sehen. Änderungen gelten nach **Speichern**.

## Fristen
Wie lange Newsletter sichtbar bleiben und wann der Multinado-Papierkorb endgültig geleert wird.

## KI
Ohne KI arbeiten nur die Regeln. Die Anbindung an Claude, ChatGPT, Gemini oder eine lokale KI folgt in einer späteren Version.
""",
        ["Hilfe"] = """
# Hilfe
Zu jeder Seite gibt es oben rechts den Button **?** oder die Taste F1. Dort steht, was die Seite macht und wie du sie benutzt.
""",
        ["Info"] = """
# Hilfe: Info
Hier findest du die Version, den Hersteller, das Impressum und die Datenschutzhinweise. Ein Klick auf die Versionsnummer unten links zeigt, was sich in jeder Version geändert hat.
""",
    };
}
