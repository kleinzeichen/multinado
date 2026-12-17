namespace Multinado.Domain;

/// <summary>
/// Reine Regelauswertung ohne Server- oder Datenbankzugriff.
/// Vorrang: Geschützt schlägt alles; sonst gewinnt die erste aktive Regel in Reihenfolge.
/// Wichtig schlägt Newsletter und Unerwünscht, damit eine Rechnung nie im Papierkorb landet,
/// nur weil sie zusätzlich einen Abmeldelink enthält.
/// </summary>
public static class Regelwerk
{
    static readonly Kategorie[] Vorrang = [Kategorie.Geschuetzt, Kategorie.Wichtig, Kategorie.SpamVerdacht, Kategorie.Unerwuenscht, Kategorie.Newsletter];

    public static bool Passt(Regel r, MailKopf m)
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
        var treffer = regeln.Where(r => r.Aktiv && Passt(r, m)).OrderBy(r => r.Reihenfolge).ThenBy(r => r.Id).ToList();
        foreach (var k in Vorrang)
        {
            var r = treffer.FirstOrDefault(t => t.Kategorie == k);
            if (r is not null) return new Einordnung(k, r, r.FristTage);
        }
        return new Einordnung(Kategorie.Normal, null, null);
    }

    /// <summary>Entscheidet die Aktion. <paramref name="standardNewsletterFrist"/> gilt, wenn die Regel keine eigene Frist hat.</summary>
    public static Entscheidung Entscheiden(MailKopf m, IEnumerable<Regel> regeln, DateTimeOffset jetzt, int standardNewsletterFrist)
    {
        var e = Einordnen(m, regeln);
        switch (e.Kategorie)
        {
            case Kategorie.Wichtig: return new(Aktion.Vorlegen, e, null);
            case Kategorie.Unerwuenscht: return new(Aktion.InPapierkorb, e, jetzt);
            case Kategorie.SpamVerdacht: return new(Aktion.Markieren, e, null);
            case Kategorie.Newsletter:
                var frist = Math.Max(0, e.FristTage ?? standardNewsletterFrist);
                var faellig = m.Datum.AddDays(frist);
                return new(faellig <= jetzt ? Aktion.InPapierkorb : Aktion.Abwarten, e, faellig);
            default: return new(Aktion.Behalten, e, null);
        }
    }

    /// <summary>Ist eine Mail im Papierkorb reif zum endgültigen Löschen auf dem Server?</summary>
    public static bool EndgueltigLoeschen(DateTimeOffset verschobenAm, int papierkorbFristTage, DateTimeOffset jetzt)
        => papierkorbFristTage > 0 && verschobenAm.AddDays(papierkorbFristTage) <= jetzt;
}
