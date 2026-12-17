using System.IO;
using System.Text.Json;

namespace Multinado.App;

/// <summary>
/// Minimale JSON-Datei außerhalb der DB (DB-Pfad muss vorher bekannt sein).
/// Alle fachlichen Einstellungen liegen in der Datenbank.
/// </summary>
public sealed class BootstrapSettings
{
    /// <summary>Leer = daten\multinado.db im Datenordner (wird nicht festgeschrieben, damit ein neuer Datenordner wirkt).</summary>
    public string DbPfad { get; set; } = "";

    [System.Text.Json.Serialization.JsonIgnore]
    public string WirksamerDbPfad => string.IsNullOrWhiteSpace(DbPfad) ? Path.Combine(DatenWurzel, "daten", "multinado.db") : DbPfad;
    /// <summary>Wurzel für Datenbank und Protokolle. Leer = %LOCALAPPDATA%\Multinado.</summary>
    public string DatenOrdner { get; set; } = "";
    /// <summary>Update-Quelle. Leer = Standard aus projekt.json, "aus" = keine Update-Prüfung.</summary>
    public string UpdateUrl { get; set; } = "";
    public double FensterBreite { get; set; } = 1150;
    public double FensterHoehe { get; set; } = 720;

    public static string Ordner => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Produkt.Name);
    public static string Datei => Path.Combine(Ordner, "bootstrap.json");

    [System.Text.Json.Serialization.JsonIgnore]
    public string DatenWurzel => string.IsNullOrWhiteSpace(DatenOrdner) ? Ordner : DatenOrdner;

    [System.Text.Json.Serialization.JsonIgnore]
    public string WirksameUpdateUrl => string.IsNullOrWhiteSpace(UpdateUrl) ? Produkt.ReleasesUrl : UpdateUrl;

    static readonly JsonSerializerOptions Opt = new() { WriteIndented = true };

    public static BootstrapSettings Laden()
    {
        Directory.CreateDirectory(Ordner);
        BootstrapSettings s;
        try { s = File.Exists(Datei) ? JsonSerializer.Deserialize<BootstrapSettings>(File.ReadAllText(Datei)) ?? new() : new(); }
        catch (JsonException) { s = new(); }
        if (!File.Exists(Datei)) s.Speichern();
        return s;
    }

    public void Speichern()
    {
        Directory.CreateDirectory(Ordner);
        File.WriteAllText(Datei, JsonSerializer.Serialize(this, Opt));
    }
}
