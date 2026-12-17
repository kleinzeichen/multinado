namespace Multinado.Domain;

/// <summary>Anzeigetexte für Auswahllisten (nur Klartext) und Rückübersetzung.</summary>
public static class Klartext
{
    public static readonly IReadOnlyDictionary<Kategorie, string> Kategorien = new Dictionary<Kategorie, string>
    {
        [Kategorie.Wichtig] = "Wichtig – vorlegen",
        [Kategorie.Geschuetzt] = "Geschützt – nie anfassen",
        [Kategorie.Newsletter] = "Newsletter – nach Frist in den Papierkorb",
        [Kategorie.Unerwuenscht] = "Unerwünscht – sofort in den Papierkorb",
        [Kategorie.SpamVerdacht] = "Spam-Verdacht – nur markieren",
        [Kategorie.Normal] = "Normal – nichts tun",
    };

    public static readonly IReadOnlyDictionary<Feld, string> Felder = new Dictionary<Feld, string>
    {
        [Feld.Absender] = "Absender",
        [Feld.AbsenderDomain] = "Absender-Domain",
        [Feld.Betreff] = "Betreff",
        [Feld.Text] = "Text der Mail",
        [Feld.Kennzeichen] = "Kennzeichen (Label)",
        [Feld.AbmeldeLink] = "Mail hat einen Abmeldelink",
        [Feld.SpamOrdner] = "Mail liegt im Spam-Ordner",
    };

    public static readonly IReadOnlyDictionary<Vergleich, string> Vergleiche = new Dictionary<Vergleich, string>
    {
        [Vergleich.Enthaelt] = "enthält",
        [Vergleich.Gleich] = "ist genau",
        [Vergleich.BeginntMit] = "beginnt mit",
        [Vergleich.EndetMit] = "endet mit",
    };

    public static readonly IReadOnlyDictionary<Aktion, string> Aktionen = new Dictionary<Aktion, string>
    {
        [Aktion.Behalten] = "bleibt",
        [Aktion.Vorlegen] = "wird vorgelegt",
        [Aktion.InPapierkorb] = "in den Papierkorb",
        [Aktion.Abwarten] = "wartet auf Frist",
        [Aktion.Markieren] = "als Spam-Verdacht markieren",
    };

    public static T Zurueck<T>(IReadOnlyDictionary<T, string> d, string text) where T : notnull
        => d.First(kv => kv.Value == text).Key;
}
