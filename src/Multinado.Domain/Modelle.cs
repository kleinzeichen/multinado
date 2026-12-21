namespace Multinado.Domain;

/// <summary>Einordnung einer Mail. Reihenfolge = Vorrang bei gleicher Regelposition nicht relevant; Vorrang regelt die Regelreihenfolge.</summary>
public enum Kategorie
{
    /// <summary>Keine Regel greift: Mail bleibt unverändert im Posteingang.</summary>
    Normal,
    /// <summary>Wird dem Nutzer vorgelegt (z. B. Anwalt, Rechnung, Behörde).</summary>
    Wichtig,
    /// <summary>Darf nie verschoben oder gelöscht werden.</summary>
    Geschuetzt,
    /// <summary>Bleibt eine Frist sichtbar, danach in den Papierkorb.</summary>
    Newsletter,
    /// <summary>Sofort in den Papierkorb.</summary>
    Unerwuenscht,
    /// <summary>Liegt im Spam-Ordner, stammt aber von einer bekannten Domain: nur markieren, nie löschen.</summary>
    SpamVerdacht,
}

/// <summary>Welcher Teil der Mail geprüft wird.</summary>
public enum Feld { Absender, AbsenderDomain, Betreff, Text, Kennzeichen, AbmeldeLink, SpamOrdner }

/// <summary>Vergleichsart (immer ohne Groß-/Kleinschreibung).</summary>
public enum Vergleich { Enthaelt, Gleich, EndetMit, BeginntMit }

/// <summary>Kopfdaten einer Mail, so wie Multinado sie zum Einordnen braucht. Text ist ein gekürzter Auszug.</summary>
public sealed record MailKopf(
    string Absender,
    string Betreff,
    DateTimeOffset Datum,
    string Text = "",
    bool HatAbmeldeLink = false,
    bool ImSpamOrdner = false,
    IReadOnlyList<string>? Kennzeichen = null)
{
    public string AbsenderDomain
    {
        get
        {
            var at = Absender.LastIndexOf('@');
            return at < 0 ? "" : Absender[(at + 1)..].Trim().TrimEnd('>').ToLowerInvariant();
        }
    }
}

/// <summary>Eine Bedingung: <see cref="Feld"/> passt per <see cref="Vergleich"/> zu einem der <see cref="Werte"/> (ODER innerhalb der Werte).</summary>
public sealed record Bedingung(Feld Feld, Vergleich Vergleich, IReadOnlyList<string> Werte)
{
    /// <summary>Abmeldelink braucht keine Werte, Spam-Ordner optional (Domains).</summary>
    public bool OhneWerte => Feld is Feld.AbmeldeLink or Feld.SpamOrdner;
}

/// <summary>Eine Regel: wenn ALLE <see cref="Bedingungen"/> passen (UND), dann <see cref="Kategorie"/>.</summary>
public sealed record Regel(
    long Id,
    string Name,
    IReadOnlyList<Bedingung> Bedingungen,
    Kategorie Kategorie,
    int? FristTage = null,
    int Reihenfolge = 0,
    bool Aktiv = true)
{
    /// <summary>Kurzform für eine Regel mit genau einer Bedingung.</summary>
    public Regel(long id, string name, Feld feld, Vergleich vergleich, IReadOnlyList<string> werte, Kategorie kategorie, int? fristTage = null, int reihenfolge = 0, bool aktiv = true)
        : this(id, name, [new Bedingung(feld, vergleich, werte)], kategorie, fristTage, reihenfolge, aktiv) { }
}

/// <summary>Ergebnis der Einordnung: Kategorie, auslösende Regel (oder null) und Frist in Tagen.</summary>
public sealed record Einordnung(Kategorie Kategorie, Regel? Regel, int? FristTage);

/// <summary>Was mit der Mail geschehen soll.</summary>
public enum Aktion
{
    /// <summary>Nichts tun.</summary>
    Behalten,
    /// <summary>Dem Nutzer in der Liste „Wichtig“ vorlegen; Mail bleibt im Posteingang.</summary>
    Vorlegen,
    /// <summary>In den Multinado-Papierkorbordner auf dem Server verschieben (umkehrbar).</summary>
    InPapierkorb,
    /// <summary>Noch innerhalb der Frist: später erneut prüfen.</summary>
    Abwarten,
    /// <summary>Als Spam-Verdacht markieren, nicht löschen.</summary>
    Markieren,
}

public sealed record Entscheidung(Aktion Aktion, Einordnung Einordnung, DateTimeOffset? FaelligAm);
