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
            if (papierkorbTage <= 0) return new Entscheidung(Aktion.ImPapierkorb, e, null);
            var faellig = seit.AddDays(papierkorbTage);
            return new Entscheidung(faellig <= jetzt ? Aktion.Loeschen : Aktion.ImPapierkorb, e, faellig);
        }
        var einordnung = Regelwerk.Einordnen(m.Kopf, regeln);
        if (einordnung.Regel is null && m.KiKategorieId is { } ki && kategorien.TryGetValue(ki, out var kat))
        {
            einordnung = new Einordnung(kat, null, null) { DurchKi = true };
            if (!kiDarfAufraeumen && kat.Behandlung is Behandlung.Sofort or Behandlung.NachFrist)
                return new Entscheidung(Aktion.Behalten, einordnung, null);
        }
        return Regelwerk.Entscheiden(m.Kopf, einordnung, jetzt);
    }
}
