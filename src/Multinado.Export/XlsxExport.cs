using System.IO.Compression;
using System.Security;
using System.Text;

namespace Multinado.Export;

/// <summary>Schreibt eine einfache Tabelle als XLSX (ein Blatt, erste Zeile fett als Überschrift), ohne Zusatzbibliothek.</summary>
public static class XlsxExport
{
    public static void Schreiben(string pfad, string blattname, IReadOnlyList<string> kopf, IEnumerable<IReadOnlyList<string>> zeilen)
    {
        var tmp = pfad + ".tmp";
        File.Delete(tmp);   // liegengebliebener Rest eines abgebrochenen Exports
        using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
        {
            void Datei(string name, string inhalt)
            {
                using var w = new StreamWriter(zip.CreateEntry(name, CompressionLevel.Optimal).Open(), new UTF8Encoding(false));
                w.Write(inhalt);
            }
            Datei("[Content_Types].xml", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/></Types>""");
            Datei("_rels/.rels", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""");
            Datei("xl/workbook.xml", $"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="{Xml(Blattname(blattname))}" sheetId="1" r:id="rId1"/></sheets></workbook>""");
            Datei("xl/_rels/workbook.xml.rels", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>""");
            Datei("xl/styles.xml", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><fonts count="2"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font></fonts><fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills><borders count="1"><border/></borders><cellStyleXfs count="1"><xf/></cellStyleXfs><cellXfs count="3"><xf/><xf fontId="1" applyFont="1"/><xf applyAlignment="1"><alignment wrapText="1" vertical="top"/></xf></cellXfs></styleSheet>""");
            var sb = new StringBuilder("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetViews><sheetView workbookViewId="0"><pane ySplit="1" topLeftCell="A2" activePane="bottomLeft" state="frozen"/></sheetView></sheetViews><sheetData>""");
            void Zeile(IReadOnlyList<string> werte, int stil)
            {
                sb.Append("<row>");
                // Text immer als Inline-Text: keine Formeln, keine automatische Umwandlung in Zahlen oder Datum
                // Excel liest höchstens 32 767 Zeichen je Zelle
                foreach (var w in werte.Select(x => x.Length > MaxZelle ? x[..(MaxZelle - 40)] + " … (gekürzt, zu lang für eine Zelle)" : x)) sb.Append($"""<c t="inlineStr" s="{stil}"><is><t xml:space="preserve">{Xml(w)}</t></is></c>""");
                sb.Append("</row>");
            }
            Zeile(kopf, 1);
            foreach (var z in zeilen) Zeile(z, 2);
            sb.Append("</sheetData></worksheet>");
            Datei("xl/worksheets/sheet1.xml", sb.ToString());
        }
        File.Move(tmp, pfad, true);
    }

    public const int MaxZelle = 32_000;

    static string Blattname(string n)
    {
        foreach (var c in "[]:*?/\\") n = n.Replace(c, ' ');
        return n.Length > 31 ? n[..31] : n.Length == 0 ? "Tabelle" : n;
    }

    /// <summary>XML-sicher; Steuerzeichen, die XML nicht erlaubt, fallen weg.</summary>
    static string Xml(string? s) => SecurityElement.Escape(new string((s ?? "").Where(c => c is '\t' or '\n' or '\r' || c >= ' ').ToArray())) ?? "";
}
