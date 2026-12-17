using System.IO;
using System.Text.Json;

namespace Multinado.App;

/// <summary>
/// Produktkennung und Adressen. Einzige Quelle ist Resources\projekt.json (eingebettet),
/// aus der auch bin\shared.ps1 die Webseiten-Übergabe erzeugt.
/// </summary>
public static class Produkt
{
    public const string Name = "Multinado";
    public const string Herausgeber = "kleinzeichen";
    public const string Zusatz = "Ein Produkt von " + Herausgeber;

    static readonly JsonElement Daten = Laden();

    static JsonElement Laden()
    {
        using var s = typeof(Produkt).Assembly.GetManifestResourceStream("projekt.json")
            ?? throw new InvalidOperationException("projekt.json fehlt im Programm.");
        return JsonDocument.Parse(s).RootElement.Clone();
    }

    static string Adr(string name) => Daten.GetProperty("adressen").GetProperty(name).GetString() ?? "";
    static string Pfad(string name) => Daten.GetProperty("adressen").GetProperty("pfade").GetProperty(name).GetString() ?? "";

    public static string BasisUrl => Adr("basisUrl").TrimEnd('/');
    public static string KontaktEmail => Adr("kontaktEmail");
    public static string HerstellerWebseite => Adr("herstellerWebseite");
    public static string ReleasesUrl => BasisUrl + Pfad("releases");
    public static string Hersteller => Daten.GetProperty("produkt").GetProperty("hersteller").GetProperty("name").GetString() ?? "";
    public static string Anschrift => Daten.GetProperty("produkt").GetProperty("hersteller").GetProperty("anschrift").GetString() ?? "";

    /// <summary>Solange die Domain noch ein Platzhalter ist, gibt es keine Update-Prüfung.</summary>
    public static bool DomainFestgelegt => !BasisUrl.Contains(".invalid", StringComparison.OrdinalIgnoreCase);

    public static string Version => typeof(Produkt).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public static string Ressource(string name)
    {
        using var s = typeof(Produkt).Assembly.GetManifestResourceStream(name);
        if (s is null) return "";
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }
}
