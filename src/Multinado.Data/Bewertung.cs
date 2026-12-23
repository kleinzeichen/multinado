using Multinado.Domain;

namespace Multinado.Data;

/// <summary>
/// Entscheidet für eine Mail aus dem lokalen Bestand, was mit ihr geschieht:
/// Mails im Multinado-Papierkorb warten auf die Löschfrist; alle anderen gehen durch die Regeln.
/// Greift keine Regel und hat die KI eine Einordnung vorgeschlagen, gilt diese; ob die KI dabei aufräumen darf
/// (Papierkorb, auch nach Frist), entscheidet <paramref name="kiDarfAufraeumen"/>.
/// </summary>
public static class Bewertung
{
    public static Entscheidung Entscheiden(GespeicherteMail m, IReadOnlyList<Regel> regeln, IReadOnlyDictionary<long, Kategorie> kategorien,
        DateTimeOffset jetzt, int papierkorbTage, bool kiDarfAufraeumen)
    {
        if (m.Papierkorb)
        {
            var seit = m.PapierkorbSeit ?? jetzt;
            var e = new Einordnung(Kategorie.Normal, null, null);
            // Auch im Papierkorb gilt Schutz (z. B. Kennzeichen „behalten“ nachträglich gesetzt): dann nie endgültig löschen
            if (Regelwerk.Einordnen(m.Kopf, regeln) is { Kategorie.Behandlung: Behandlung.Schuetzen } schutz) return new Entscheidung(Aktion.ImPapierkorb, schutz, null);
            if (papierkorbTage <= 0) return new Entscheidung(Aktion.ImPapierkorb, e, null);
            papierkorbTage = Math.Min(papierkorbTage, Regelwerk.MaxFrist);
            var faellig = seit.AddDays(papierkorbTage);
            return new Entscheidung(faellig <= jetzt ? Aktion.Loeschen : Aktion.ImPapierkorb, e, faellig);
        }
        var einordnung = Regelwerk.Einordnen(m.Kopf, regeln);
        if (einordnung.Regel is null && m.KiKategorieId is { } ki && kategorien.TryGetValue(ki, out var kat))
        {
            einordnung = new Einordnung(kat, null, null) { DurchKi = true };
            // ohne „KI darf aufräumen“ verändert eine KI-Schätzung nichts auf dem Server (auch kein Kennzeichen)
            if (!kiDarfAufraeumen && kat.Behandlung is Behandlung.Sofort or Behandlung.NachFrist or Behandlung.Markieren)
                return new Entscheidung(Aktion.Behalten, einordnung, null);
        }
        var ergebnis = Regelwerk.Entscheiden(m.Kopf, einordnung, jetzt);
        // Vom Nutzer aus dem Papierkorb zurückgeholt: nicht erneut aufräumen
        if (m.VomNutzerZurueck && ergebnis.Aktion is Aktion.InPapierkorb or Aktion.Abwarten)
            return new Entscheidung(Aktion.Behalten, einordnung with { VomNutzerZurueck = true }, null);
        return ergebnis;
    }
}
