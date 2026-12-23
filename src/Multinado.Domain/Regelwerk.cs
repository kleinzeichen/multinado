namespace Multinado.Domain;

/// <summary>
/// Reine Regelauswertung ohne Server- oder Datenbankzugriff.
/// Vorrang (Entscheidung Olli 2026-12-18): die Liste wird von oben nach unten geprüft, die erste passende aktive
/// Regel gewinnt (kleinste Reihenfolge zuerst). Die Vorlagen sind so sortiert, dass „behalten“ und wichtige Mails
/// vor Newslettern und Unerwünschtem stehen. Innerhalb einer Regel müssen alle Bedingungen passen (UND).
/// </summary>
public static class Regelwerk
{
    public static bool Passt(Regel r, MailKopf m) => r.Bedingungen.Count > 0 && r.Bedingungen.All(b => Passt(b, m));

    public static bool Passt(Bedingung r, MailKopf m)
    {
        if (r.Feld == Feld.AbmeldeLink) return m.HatAbmeldeLink;
        if (r.Feld == Feld.SpamOrdner && r.Werte.Count == 0) return m.ImSpamOrdner;
        if (r.Feld == Feld.SpamOrdner)
            return m.ImSpamOrdner && r.Werte.Any(w => Vergleiche(m.AbsenderDomain, w, Vergleich.EndetMit, domain: true));
        if (r.Feld == Feld.Kennzeichen)
            return (m.Kennzeichen ?? []).Any(k => r.Werte.Any(w => Vergleiche(k, w, r.Vergleich)));
        var text = r.Feld switch
        {
            Feld.Absender => m.Absender,
            Feld.AbsenderDomain => m.AbsenderDomain,
            Feld.Betreff => m.Betreff,
            Feld.Text => m.Text,
            _ => "",
        };
        var domain = r.Feld is Feld.Absender or Feld.AbsenderDomain;
        return r.Werte.Any(w => Vergleiche(text, w, r.Vergleich, domain));
    }

    static bool Vergleiche(string text, string wert, Vergleich v, bool domain = false)
    {
        wert = wert.Trim();
        if (wert.Length == 0 || string.IsNullOrEmpty(text)) return false;
        const StringComparison ic = StringComparison.OrdinalIgnoreCase;
        return v switch
        {
            Vergleich.Gleich => string.Equals(text.Trim(), wert, ic),
            Vergleich.BeginntMit => text.TrimStart().StartsWith(wert, ic),
            // Domain-Vergleich: "bank.de" passt auf "bank.de" und "post.bank.de", nicht auf "meinebank.de"
            Vergleich.EndetMit => text.EndsWith(wert, ic) && (!domain || text.Length == wert.Length || wert.StartsWith('.') || wert.StartsWith('@') || text[text.Length - wert.Length - 1] is '.' or '@'),
            _ => text.Contains(wert, ic),
        };
    }

    public static Einordnung Einordnen(MailKopf m, IEnumerable<Regel> regeln)
    {
        var r = regeln.Where(r => r.Aktiv).OrderBy(r => r.Reihenfolge).ThenBy(r => r.Id).FirstOrDefault(r => Passt(r, m));
        return r is null ? new Einordnung(Kategorie.Normal, null, null) : new Einordnung(r.Kategorie, r, r.FristTage);
    }

    /// <summary>
    /// Entscheidet die Aktion. Frist bei <see cref="Behandlung.NachFrist"/>: eigene Frist der Regel, sonst Frist der Einordnung,
    /// sonst <paramref name="standardFrist"/>.
    /// </summary>
    public static Entscheidung Entscheiden(MailKopf m, IEnumerable<Regel> regeln, DateTimeOffset jetzt, int standardFrist = 0)
        => Entscheiden(m, Einordnen(m, regeln), jetzt, standardFrist);

    /// <summary>Längste wirksame Frist in Tagen (10 Jahre).</summary>
    public const int MaxFrist = 3650;

    /// <summary>Entscheidet die Aktion für eine bereits feststehende Einordnung (z. B. von der KI).</summary>
    public static Entscheidung Entscheiden(MailKopf m, Einordnung e, DateTimeOffset jetzt, int standardFrist = 0)
    {
        switch (e.Kategorie.Behandlung)
        {
            case Behandlung.Vorlegen: return new(Aktion.Vorlegen, e, null);
            case Behandlung.Sofort: return new(Aktion.InPapierkorb, e, jetzt);
            case Behandlung.Markieren: return new(Aktion.Markieren, e, null);
            case Behandlung.NachFrist:
                var frist = Math.Clamp(e.FristTage ?? e.Kategorie.FristTage ?? standardFrist, 0, MaxFrist);
                // unsinnige Datumsangaben (z. B. Jahr 9999) dürfen die Berechnung nicht sprengen
                var faellig = m.Datum > DateTimeOffset.MaxValue.AddDays(-MaxFrist - 1) ? DateTimeOffset.MaxValue : m.Datum.AddDays(frist);
                return new(faellig <= jetzt ? Aktion.InPapierkorb : Aktion.Abwarten, e, faellig);
            default: return new(Aktion.Behalten, e, null);
        }
    }

    /// <summary>Ist eine Mail im Papierkorb reif zum endgültigen Löschen auf dem Server?</summary>
    public static bool EndgueltigLoeschen(DateTimeOffset verschobenAm, int papierkorbFristTage, DateTimeOffset jetzt)
        => papierkorbFristTage > 0 && verschobenAm.AddDays(papierkorbFristTage) <= jetzt;
}
