using Multinado.Export;
using Multinado.Import;
using Multinado.Mail;

namespace Multinado.Tests;

public sealed class ImportExportTests : IDisposable
{
    readonly string _ordner = Path.Combine(Path.GetTempPath(), "mn-imp-" + Guid.NewGuid().ToString("N"));
    public ImportExportTests() => Directory.CreateDirectory(_ordner);
    public void Dispose() { try { Directory.Delete(_ordner, true); } catch { } }

    [Fact]
    public void Csv_Liste_wird_in_Adressen_und_Domains_getrennt()
    {
        var datei = Path.Combine(_ordner, "liste.csv");
        File.WriteAllText(datei, "Absender;Bemerkung\r\nInfo@Shop.de;x\r\n\"Max <max@kanzlei-mueller.de>\"\r\n@werbung.com\r\nnewsletter.example.org\r\ninfo@shop.de\r\nkein eintrag\r\n");
        var l = ListenImport.Lesen(datei);
        Assert.Equal(["info@shop.de", "max@kanzlei-mueller.de"], l.Adressen);
        Assert.Equal(["newsletter.example.org", "werbung.com"], l.Domains);
        Assert.Equal(4, l.Uebersprungen);   // Absender, Bemerkung, x, „kein eintrag“
    }

    [Fact]
    public void Xlsx_Export_laesst_sich_wieder_einlesen()
    {
        var datei = Path.Combine(_ordner, "regeln.xlsx");
        XlsxExport.Schreiben(datei, "Regeln", ["Absender", "Hinweis"], [["chef@firma.de", "=SUMME(A1)"], ["firma.de", "<b>&\u0001"]]);
        var zellen = ListenImport.XlsxZellen(datei);
        Assert.Contains("chef@firma.de", zellen);
        Assert.Contains("=SUMME(A1)", zellen);   // als Text, nicht als Formel
        Assert.Contains("<b>&", zellen);
        var l = ListenImport.Lesen(datei);
        Assert.Equal(["chef@firma.de"], l.Adressen);
        Assert.Equal(["firma.de"], l.Domains);
        Assert.False(File.Exists(datei + ".tmp"));
    }

    [Theory]
    [InlineData("..\\..\\Windows\\evil.exe", "evil.exe")]
    [InlineData("a/b/rechnung.pdf", "rechnung.pdf")]
    [InlineData("Re: Ihre Rechnung?", "Re_ Ihre Rechnung_")]
    [InlineData("CON.txt", "_CON.txt")]
    [InlineData("   ", "Anhang")]
    [InlineData("COM7.pdf", "_COM7.pdf")]
    [InlineData("Rechnung 10/2026", "Rechnung 10-2026", true)]
    public void Dateinamen_sind_sicher(string ein, string aus, bool betreff = false) =>
        Assert.Equal(aus, betreff ? ImapDienst.DateinameAusText(ein, "Anhang") : ImapDienst.Dateiname(ein, "Anhang"));

    [Fact]
    public void Lange_Namen_und_Zellen_werden_gekuerzt()
    {
        var n = ImapDienst.Dateiname("2026-12-23 Rechnung Nr. 4711. " + new string('x', 200), "Mail");
        Assert.True(n.Length <= 120);
        Assert.Equal("bericht.pdf", ImapDienst.Dateiname(new string('a', 300) + "/bericht.pdf", "A"));
        Assert.EndsWith(".pdf", ImapDienst.Dateiname(new string('a', 300) + ".pdf", "A"));
        var datei = Path.Combine(_ordner, "lang.xlsx");
        File.WriteAllText(datei + ".tmp", "Rest");
        XlsxExport.Schreiben(datei, "R", ["A"], [[new string('y', 40_000)]]);
        Assert.True(ListenImport.XlsxZellen(datei).Max(z => z.Length) <= XlsxExport.MaxZelle);
        Assert.Empty(ListenImport.Auswerten(["rechnung.pdf"]).Domains);
    }
}
