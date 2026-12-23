namespace Multinado.Domain;

/// <summary>Anzeigetexte für Auswahllisten (nur Klartext) und Rückübersetzung.</summary>
public static class Klartext
{
    /// <summary>Behandlungen in Auswahllisten.</summary>
    public static readonly IReadOnlyDictionary<Behandlung, string> Behandlungen = new Dictionary<Behandlung, string>
    {
        [Behandlung.Vorlegen] = "vorlegen (wichtig)",
        [Behandlung.Schuetzen] = "schützen (nie anfassen)",
        [Behandlung.NachFrist] = "nach Frist in den Papierkorb",
        [Behandlung.Sofort] = "sofort in den Papierkorb",
        [Behandlung.Markieren] = "nur markieren",
        [Behandlung.Behalten] = "nichts tun",
    };

    /// <summary>Kurztext mit Frist, z. B. „nach 3 Tagen in den Papierkorb“.</summary>
    public static string BehandlungKurz(Behandlung b, int? frist) =>
        b == Behandlung.NachFrist ? $"nach {frist ?? 0} {(frist == 1 ? "Tag" : "Tagen")} in den Papierkorb" : Behandlungen[b];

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
        [Aktion.Markieren] = "wird markiert",
        [Aktion.ImPapierkorb] = "im Papierkorb",
        [Aktion.Loeschen] = "wird endgültig gelöscht",
        [Aktion.Zurueckgeholt] = "zurückgeholt",
    };

    /// <summary>Ergebnis im Protokoll, wenn Multinado die Aktion auf dem Mailserver tatsächlich ausgeführt hat.</summary>
    public static readonly IReadOnlyDictionary<Aktion, string> Ausgefuehrt = new Dictionary<Aktion, string>
    {
        [Aktion.InPapierkorb] = "in den Papierkorb verschoben",
        [Aktion.Loeschen] = "endgültig gelöscht",
        [Aktion.Zurueckgeholt] = "aus dem Papierkorb zurückgeholt",
        [Aktion.Markieren] = "als „SpamVerdacht“ gekennzeichnet",
    };

    public static T Zurueck<T>(IReadOnlyDictionary<T, string> d, string text) where T : notnull
        => d.First(kv => kv.Value == text).Key;
}
