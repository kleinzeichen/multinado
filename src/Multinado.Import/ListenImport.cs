using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Multinado.Import;

/// <summary>Ergebnis eines Listen-Imports: gefundene Adressen und Domains (ohne Doppelte, klein geschrieben) und übersprungene Einträge.</summary>
public sealed record ImportListe(IReadOnlyList<string> Adressen, IReadOnlyList<string> Domains, int Uebersprungen);

/// <summary>
/// Liest Absender- und Domainlisten aus CSV/TXT (Trennzeichen ; , Tab oder Zeilenumbruch) oder XLSX (alle Zellen aller Tabellenblätter).
/// Jede Zelle ist ein Eintrag: Adressen (a@b.de, auch „Name &lt;a@b.de&gt;“) oder Domains (b.de, @b.de). Alles andere wird übersprungen,
/// z. B. Überschriften. Es wird nichts ausgeführt und nichts nachgeladen.
/// </summary>
public static partial class ListenImport
{
    const long MaxGroesse = 20_000_000;
    /// <summary>Häufige Dateiendungen: „rechnung.pdf“ in einer Liste ist keine Domain.</summary>
    static readonly HashSet<string> Dateiendungen = ["pdf", "doc", "docx", "xls", "xlsx", "xlsm", "csv", "txt", "jpg", "jpeg", "png", "gif", "zip", "exe", "html", "htm", "eml", "msg", "odt", "ods", "pptx", "ppt", "xml", "json"];

    [GeneratedRegex(@"^[^\s@<>""]+@([a-z0-9-]+\.)+[a-z]{2,}$", RegexOptions.IgnoreCase)] private static partial Regex AdressMuster();
    [GeneratedRegex(@"^([a-z0-9]([a-z0-9-]*[a-z0-9])?\.)+[a-z]{2,}$", RegexOptions.IgnoreCase)] private static partial Regex DomainMuster();
    [GeneratedRegex(@"<([^<>]+@[^<>]+)>")] private static partial Regex SpitzeKlammern();

    public static ImportListe Lesen(string pfad)
    {
        var info = new FileInfo(pfad);
        if (!info.Exists) throw new FileNotFoundException("Die Datei wurde nicht gefunden.", pfad);
        if (info.Length > MaxGroesse) throw new InvalidDataException("Die Datei ist zu groß (höchstens 20 MB).");
        var zellen = Path.GetExtension(pfad).Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ? XlsxZellen(pfad) : TextZellen(File.ReadAllText(pfad, Encoding.UTF8));
        return Auswerten(zellen);
    }

    public static ImportListe Auswerten(IEnumerable<string> zellen)
    {
        var adressen = new SortedSet<string>(StringComparer.Ordinal);
        var domains = new SortedSet<string>(StringComparer.Ordinal);
        var uebersprungen = 0;
        foreach (var roh in zellen)
        {
            var z = roh.Trim().Trim('"', '\'').Trim();
            if (z.Length == 0) continue;
            if (SpitzeKlammern().Match(z) is { Success: true } m) z = m.Groups[1].Value.Trim();
            if (z.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)) z = z[7..];
            z = z.ToLowerInvariant();
            if (AdressMuster().IsMatch(z)) adressen.Add(z);
            else if (DomainMuster().IsMatch(z.TrimStart('@', '.')) && !Dateiendungen.Contains(z[(z.LastIndexOf('.') + 1)..])) domains.Add(z.TrimStart('@', '.'));
            else uebersprungen++;
        }
        return new ImportListe([.. adressen], [.. domains], uebersprungen);
    }

    public static IEnumerable<string> TextZellen(string text) =>
        text.Split(['\r', '\n', ';', ',', '\t'], StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Liest alle Zellwerte einer XLSX-Datei (gemeinsame Zeichenketten, Inline-Text und Zahlen) ohne Zusatzbibliothek.</summary>
    public static List<string> XlsxZellen(string pfad)
    {
        using var zip = ZipFile.OpenRead(pfad);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var gemeinsam = new List<string>();
        if (zip.GetEntry("xl/sharedStrings.xml") is { } ss)
            gemeinsam.AddRange(Laden(ss).Root!.Elements(ns + "si").Select(si => string.Concat(si.Descendants(ns + "t").Select(t => t.Value))));
        var werte = new List<string>();
        foreach (var blatt in zip.Entries.Where(e => e.FullName.StartsWith("xl/worksheets/", StringComparison.OrdinalIgnoreCase) && e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
            foreach (var c in Laden(blatt).Descendants(ns + "c"))
            {
                var typ = (string?)c.Attribute("t");
                if (typ == "inlineStr") werte.Add(string.Concat(c.Descendants(ns + "t").Select(t => t.Value)));
                else if (c.Element(ns + "v")?.Value is { } v)
                    werte.Add(typ == "s" && int.TryParse(v, out var i) && i >= 0 && i < gemeinsam.Count ? gemeinsam[i] : v);
            }
        return werte;
    }

    static XDocument Laden(ZipArchiveEntry e)
    {
        if (e.Length > 200_000_000) throw new InvalidDataException("Die Tabelle ist zu groß.");
        using var s = e.Open();
        // keine DTDs, keine externen Verweise
        using var r = System.Xml.XmlReader.Create(s, new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(r);
    }
}
