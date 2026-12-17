using System.Text;
using Multinado.Data;

namespace Multinado.Export;

/// <summary>CSV-Export (Semikolon, UTF-8 mit BOM, damit Excel Umlaute richtig zeigt).</summary>
public static class CsvExport
{
    public static string Feld(string? s)
    {
        s ??= "";
        // Formel-Injektion in Tabellenprogrammen verhindern
        if (s.Length > 0 && "=+-@\t\r".Contains(s[0])) s = "'" + s;
        return s.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }

    public static void Protokoll(IEnumerable<ProtokollEintrag> eintraege, string pfad)
    {
        var sb = new StringBuilder("Zeit;Absender;Betreff;Datum;Kategorie;Aktion;Regel;Vorschau\r\n");
        foreach (var e in eintraege)
            sb.Append(string.Join(';', Feld(e.Zeit), Feld(e.Absender), Feld(e.Betreff), Feld(e.Datum), Feld(e.Kategorie), Feld(e.Aktion), Feld(e.RegelName), e.Vorschau ? "ja" : "nein")).Append("\r\n");
        File.WriteAllText(pfad, sb.ToString(), new UTF8Encoding(true));
    }
}
