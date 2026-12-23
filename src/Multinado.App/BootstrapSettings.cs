using System.IO;
using System.Text.Json;
using Multinado.Data;

namespace Multinado.App;

/// <summary>
/// Minimale JSON-Datei außerhalb der DB (DB-Pfad muss vorher bekannt sein). Alle fachlichen Einstellungen liegen in der Datenbank.
/// Speicherorte (Blaupause Talerwabe): Velopack installiert nach %LOCALAPPDATA%\Multinado und löscht diesen Ordner beim Deinstallieren.
/// Deshalb liegt bootstrap.json in %APPDATA%\Multinado und die Daten standardmäßig in %LOCALAPPDATA%\Multinado-Daten (wählbar).
/// </summary>
public sealed class BootstrapSettings
{
    /// <summary>Nur für Entwickler: fester Datenbankpfad. Leer = daten\multinado.db im Datenordner.</summary>
    public string DbPfad { get; set; } = "";
    /// <summary>Wurzel für Datenbank (daten\) und Protokolle (logs\). Leer = Standard (%LOCALAPPDATA%\Multinado-Daten).</summary>
    public string DatenOrdner { get; set; } = "";
    /// <summary>Update-Quelle. Leer = Standard aus projekt.json, "aus" = keine Update-Prüfung.</summary>
    public string UpdateUrl { get; set; } = "";
    public double FensterBreite { get; set; } = 1150;
    public double FensterHoehe { get; set; } = 720;

    /// <summary>Hinweis nach dem Start (z. B. Daten umgezogen). Wird nicht gespeichert.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? StartHinweis { get; set; }

    /// <summary>Ordner der bootstrap.json (übersteht Update, Deinstallation und Neuinstallation).</summary>
    public static string Ordner => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Produkt.Name);
    public static string Datei => Path.Combine(Ordner, "bootstrap.json");
    /// <summary>Programmordner von Velopack (bis 0.10.2 auch Ort von bootstrap.json und Daten; wird beim Deinstallieren gelöscht).</summary>
    public static string InstallOrdner => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Produkt.Name);
    public static string StandardDatenWurzel => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Produkt.Name + "-Daten");
    public static string DbPfadIn(string wurzel) => Path.Combine(wurzel, "daten", "multinado.db");

    [System.Text.Json.Serialization.JsonIgnore]
    public string DatenWurzel => string.IsNullOrWhiteSpace(DatenOrdner) ? StandardDatenWurzel : DatenOrdner;

    [System.Text.Json.Serialization.JsonIgnore]
    public string WirksamerDbPfad => string.IsNullOrWhiteSpace(DbPfad) ? DbPfadIn(DatenWurzel) : DbPfad;

    [System.Text.Json.Serialization.JsonIgnore]
    public string WirksameUpdateUrl => string.IsNullOrWhiteSpace(UpdateUrl) ? Produkt.ReleasesUrl : UpdateUrl;

    static readonly JsonSerializerOptions Opt = new() { WriteIndented = true };

    static BootstrapSettings? Lesen(string datei)
    {
        try { return File.Exists(datei) ? JsonSerializer.Deserialize<BootstrapSettings>(File.ReadAllText(datei)) : null; }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>
    /// Lädt die Start-Einstellungen. Nie wird etwas gelöscht oder überschrieben:
    /// 1. bootstrap.json am neuen Ort, sonst die alte aus dem Programmordner übernehmen (sie bleibt liegen).
    /// 2. Standard-Datenordner ohne Datenbank, aber alte Datenbank im Programmordner: per SQLite-Backup kopieren und prüfen;
    ///    die alte bleibt als Kopie liegen. Schlägt das fehl, wird am alten Ort weitergearbeitet und ein Hinweis gezeigt.
    /// </summary>
    public static BootstrapSettings Laden()
    {
        Directory.CreateDirectory(Ordner);
        var s = Lesen(Datei);
        var speichern = s is null;
        if (s is null && File.Exists(Datei))
        {
            // vorhanden, aber unlesbar: nicht stillschweigend überschreiben, sondern beiseitelegen und darauf hinweisen
            var defekt = Path.Combine(Ordner, $"bootstrap-unlesbar-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            var gesichert = false;
            try { File.Copy(Datei, defekt); gesichert = true; } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            s = new BootstrapSettings { StartHinweis = $"Die Startdatei {Datei} war nicht lesbar" + (gesichert ? $" und wurde als {Path.GetFileName(defekt)} beiseitegelegt. " : " und wurde durch eine neue ersetzt. ") +
                "Falls du einen eigenen Datenordner eingestellt hattest, wähle ihn unter Einstellungen → „Speicherort“ erneut und nimm „Vorhandene verwenden“." };
        }
        s ??= Lesen(Path.Combine(InstallOrdner, "bootstrap.json")) ?? new();
        if (!string.IsNullOrWhiteSpace(s.DatenOrdner) && ImProgrammordner(s.DatenOrdner) && !File.Exists(DbPfadIn(s.DatenOrdner))) s.DatenOrdner = "";
        var altDb = DbPfadIn(InstallOrdner);
        if (string.Equals(s.DbPfad, altDb, StringComparison.OrdinalIgnoreCase)) s.DbPfad = "";
        // Ein früher gescheiterter Umzug hinterlässt DatenOrdner = Programmordner: dann jedes Mal neu versuchen
        if (string.Equals(s.DatenOrdner?.TrimEnd('\\'), InstallOrdner, StringComparison.OrdinalIgnoreCase)) { s.DatenOrdner = ""; speichern = true; }
        if (string.IsNullOrWhiteSpace(s.DbPfad) && string.IsNullOrWhiteSpace(s.DatenOrdner) && !File.Exists(DbPfadIn(StandardDatenWurzel)) && File.Exists(altDb))
        {
            if (Datenordner.Kopieren(altDb, DbPfadIn(StandardDatenWurzel)) is { } fehler)
            {
                s.DatenOrdner = InstallOrdner;
                s.StartHinweis = Anhaengen(s.StartHinweis, $"Deine Daten liegen noch im Programmordner ({InstallOrdner}) und konnten nicht in einen sicheren Ordner kopiert werden ({fehler}). " +
                    "Bitte verlege sie unter Einstellungen → „Speicherort“, sonst gehen sie beim Deinstallieren verloren. Multinado versucht das Kopieren bei jedem Start erneut.");
            }
            else
                s.StartHinweis = Anhaengen(s.StartHinweis, $"Multinado hat deine Daten aus dem Programmordner in einen eigenen Datenordner kopiert: {StandardDatenWurzel}. " +
                    "Dort sind sie auch bei einer Deinstallation sicher. Die alte Kopie im Programmordner bleibt vorerst liegen.");
            speichern = true;
        }
        else if (!string.IsNullOrWhiteSpace(s.DatenOrdner) && !File.Exists(DbPfadIn(s.DatenOrdner)))
            s.StartHinweis = Anhaengen(s.StartHinweis, $"Im eingestellten Datenordner {s.DatenOrdner} lag keine Datenbank. Multinado legt dort eine neue, leere an. " +
                "Liegen deine Daten auf einem Laufwerk, das gerade nicht angeschlossen ist? Dann beende Multinado, schließe das Laufwerk an und starte neu.");
        if (speichern) s.Speichern();
        return s;
    }

    static string? Anhaengen(string? bisher, string neu) => string.IsNullOrEmpty(bisher) ? neu : bisher + "\n\n" + neu;

    /// <summary>Liegt der Ordner im Velopack-Programmordner (wird beim Deinstallieren gelöscht)?</summary>
    public static bool ImProgrammordner(string ordner)
    {
        var o = Path.GetFullPath(ordner.Trim()).TrimEnd('\\');
        return o.Equals(InstallOrdner, StringComparison.OrdinalIgnoreCase) || o.StartsWith(InstallOrdner + "\\", StringComparison.OrdinalIgnoreCase);
    }

    public void Speichern()
    {
        Directory.CreateDirectory(Ordner);
        File.WriteAllText(Datei, JsonSerializer.Serialize(this, Opt));
    }
}

/// <summary>Verlegt die Datenbank in einen anderen Ordner (Kopie per SQLite-Backup mit Prüfung; der alte Ordner bleibt unverändert).</summary>
public static class Datenordner
{
    /// <summary>Warnung für ungünstige Ziele (Cloud-Sync, Netzlaufwerk, Programmordner) oder null.</summary>
    public static string? Warnung(string ziel)
    {
        var z = ziel.Replace('/', '\\');
        if (z.StartsWith(@"\\", StringComparison.Ordinal))
            return "Das Ziel liegt auf einem Netzlaufwerk. Datenbanken laufen dort oft unzuverlässig, und bei einem Verbindungsabbruch drohen Schäden.";
        foreach (var n in new[] { "OneDrive", "Dropbox", "Google Drive", "iCloud", "Nextcloud" })
            if (z.Contains(n, StringComparison.OrdinalIgnoreCase))
                return $"Das Ziel liegt in einem Cloud-Ordner ({n}). Deine Daten würden damit in eine Cloud kopiert, und die Synchronisierung kann die Datenbank beschädigen.";
        return null;
    }

    /// <summary>Kopiert eine Datenbank per Backup nach <paramref name="ziel"/> und prüft die Kopie. null = Erfolg, sonst Fehlertext.</summary>
    public static string? Kopieren(string quelle, string ziel)
    {
        try
        {
            if (File.Exists(ziel)) return $"Am Ziel liegt schon eine Datenbank ({ziel}).";
            Directory.CreateDirectory(Path.GetDirectoryName(ziel)!);
            // erst unter Zwischennamen kopieren und prüfen, dann umbenennen: ein Abbruch hinterlässt nie eine halbe multinado.db
            var tmp = ziel + ".kopie";
            try { File.Delete(tmp); } catch (IOException) { }
            var q = new Datenbank(quelle);
            try
            {
                q.Sichern(tmp);
                long soll = Zaehle(q), ist = Zaehle(new Datenbank(tmp));
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                if (ist != soll) return "Die Prüfung der kopierten Datenbank ist fehlgeschlagen.";
                File.Move(tmp, ziel);
                return null;
            }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } }
        }
        catch (Exception ex) { return ex.Message; }
    }

    static long Zaehle(Datenbank db)
    {
        using var c = db.Oeffnen();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master";
        var n = Convert.ToInt64(cmd.ExecuteScalar());
        foreach (var t in new[] { "konto", "regel", "einstellung" })
        {
            cmd.CommandText = $"SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='{t}'";
            if (Convert.ToInt64(cmd.ExecuteScalar()) == 0) continue;
            cmd.CommandText = $"SELECT COUNT(*) FROM {t}";
            n += Convert.ToInt64(cmd.ExecuteScalar()) * 1000;
        }
        return n;
    }

    /// <summary>Verlegt die laufende Datenbank in <paramref name="zielOrdner"/>. null = Erfolg (danach Neustart nötig), sonst Fehlertext.</summary>
    public static string? Verlegen(string zielOrdner)
    {
        zielOrdner = Path.GetFullPath(zielOrdner.Trim()).TrimEnd('\\');
        if (BootstrapSettings.ImProgrammordner(zielOrdner)) return "Der Programmordner wird beim Deinstallieren gelöscht. Bitte einen anderen Ordner wählen.";
        if (string.Equals(zielOrdner, App.Bootstrap.DatenWurzel.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return "Das ist bereits der aktuelle Datenordner.";
        var ziel = BootstrapSettings.DbPfadIn(zielOrdner);
        if (File.Exists(ziel)) return $"Im Zielordner liegt schon eine Multinado-Datenbank ({ziel}). Sie wird nicht überschrieben.";
        if (Kopieren(App.Db.Pfad, ziel) is { } f) return f;
        Uebernehmen(zielOrdner);
        return null;
    }

    /// <summary>Liegt im Ordner schon eine Multinado-Datenbank?</summary>
    public static bool Vorhanden(string ordner) => File.Exists(BootstrapSettings.DbPfadIn(Path.GetFullPath(ordner.Trim())));

    /// <summary>Wechselt auf eine im Ordner vorhandene Datenbank, ohne etwas zu kopieren (Neustart nötig).</summary>
    public static void Uebernehmen(string ordner)
    {
        ordner = Path.GetFullPath(ordner.Trim()).TrimEnd('\\');
        App.Bootstrap.DatenOrdner = string.Equals(ordner, BootstrapSettings.StandardDatenWurzel, StringComparison.OrdinalIgnoreCase) ? "" : ordner;
        App.Bootstrap.DbPfad = "";
        App.Bootstrap.Speichern();
    }
}
