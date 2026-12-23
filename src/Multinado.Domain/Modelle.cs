namespace Multinado.Domain;

/// <summary>Was mit Mails einer Einordnung geschieht.</summary>
public enum Behandlung
{
    /// <summary>Nichts tun: Mail bleibt im Posteingang.</summary>
    Behalten,
    /// <summary>Dem Nutzer vorlegen (z. B. Anwalt, Rechnung, Behörde); Mail bleibt im Posteingang.</summary>
    Vorlegen,
    /// <summary>Darf nie verschoben oder gelöscht werden.</summary>
    Schuetzen,
    /// <summary>Bleibt eine Frist sichtbar, danach in den Papierkorb.</summary>
    NachFrist,
    /// <summary>Sofort in den Papierkorb.</summary>
    Sofort,
    /// <summary>Nur markieren (z. B. Spam-Verdacht), nie verschieben oder löschen.</summary>
    Markieren,
}

/// <summary>
/// Eine Einordnung aus der Liste „Einordnungen“ (vom Nutzer erweiterbar): Name, Behandlung und bei <see cref="Behandlung.NachFrist"/>
/// die Frist in Tagen. Die statischen Felder sind die mitgelieferten Einordnungen mit den Ids aus Migration 007.
/// </summary>
public sealed record Kategorie(long Id, string Name, Behandlung Behandlung, int? FristTage = null, int Reihenfolge = 0, string Beschreibung = "")
{
    /// <summary>Keine Regel greift.</summary>
    public static readonly Kategorie Normal = new(0, "Ohne Einordnung", Behandlung.Behalten);
    public static readonly Kategorie Geschuetzt = new(1, "Geschützt", Behandlung.Schuetzen, null, 10);
    public static readonly Kategorie Wichtig = new(2, "Wichtig", Behandlung.Vorlegen, null, 20);
    public static readonly Kategorie SpamVerdacht = new(3, "Spam-Verdacht", Behandlung.Markieren, null, 30);
    public static readonly Kategorie Unerwuenscht = new(4, "Unerwünscht", Behandlung.Sofort, null, 40);
    public static readonly Kategorie Newsletter = new(5, "Newsletter", Behandlung.NachFrist, 3, 50);

    /// <summary>Anzeige in Auswahllisten, z. B. „Newsletter – nach 3 Tagen in den Papierkorb“.</summary>
    public string Anzeige => $"{Name} – {Klartext.BehandlungKurz(Behandlung, FristTage)}";

    public override string ToString() => Name;

    /// <summary>Gleich ist, was dieselbe Id hat (Name oder Frist können sich zwischendurch geändert haben).</summary>
    public bool Equals(Kategorie? other) => other is not null && other.Id == Id;
    public override int GetHashCode() => Id.GetHashCode();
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
    IReadOnlyList<string>? Kennzeichen = null,
    string MessageId = "")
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

/// <summary>Eine Mail aus dem Postfach samt Ordnername und UID (nur Kopfdaten und kurzer Textauszug).</summary>
public sealed record PostfachMail(string Ordner, uint Uid, MailKopf Kopf);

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
public sealed record Einordnung(Kategorie Kategorie, Regel? Regel, int? FristTage)
{
    /// <summary>Wahr, wenn keine Regel gegriffen hat und die KI die Einordnung vorgeschlagen hat.</summary>
    public bool DurchKi { get; init; }
    /// <summary>Wahr, wenn der Nutzer die Mail aus dem Papierkorb zurückgeholt hat und sie deshalb bleibt.</summary>
    public bool VomNutzerZurueck { get; init; }
}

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
    /// <summary>Liegt im Multinado-Papierkorb; wird ab <see cref="Entscheidung.FaelligAm"/> endgültig gelöscht.</summary>
    ImPapierkorb,
    /// <summary>Liegt im Multinado-Papierkorb und hat die Frist erreicht: endgültig vom Server löschen.</summary>
    Loeschen,
    /// <summary>Nur im Protokoll: vom Nutzer aus dem Multinado-Papierkorb in den Posteingang zurückgeholt.</summary>
    Zurueckgeholt,
}

public sealed record Entscheidung(Aktion Aktion, Einordnung Einordnung, DateTimeOffset? FaelligAm);
