using Microsoft.Data.Sqlite;

namespace Multinado.Data;

/// <summary>SQLite-Zugang. Verbindung pro Operation; foreign_keys immer an.</summary>
public sealed class Datenbank
{
    public string Pfad { get; }
    readonly string _cs;

    public Datenbank(string pfad)
    {
        Pfad = pfad;
        var ordner = Path.GetDirectoryName(Path.GetFullPath(pfad));
        if (!string.IsNullOrEmpty(ordner)) Directory.CreateDirectory(ordner);
        _cs = new SqliteConnectionStringBuilder
        {
            DataSource = pfad,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();
    }

    /// <summary>Wahr = nur lesender Zugriff (z. B. Testzeitraum abgelaufen).</summary>
    public bool Schreibsperre { get; set; }

    public SqliteConnection Oeffnen()
    {
        var c = new SqliteConnection(_cs);
        c.Open();
        using (var bt = c.CreateCommand()) { bt.CommandText = "PRAGMA busy_timeout = 10000"; bt.ExecuteNonQuery(); }
        if (Schreibsperre)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "PRAGMA query_only = ON";
            cmd.ExecuteNonQuery();
        }
        return c;
    }

    /// <summary>
    /// Legt bei ausstehenden Migrationen vorher eine Sicherung an (Ordner „sicherung“ neben der Datenbank, die letzten 5 bleiben),
    /// schaltet auf WAL (Lesen während des Einlesens im Hintergrund) und wendet die Migrationen an.
    /// </summary>
    public void Initialisieren(string? version = null)
    {
        if (File.Exists(Pfad) && new FileInfo(Pfad).Length > 0 && MigrationRunner.Offen(this) > 0)
        {
            var ordner = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Pfad))!, "sicherung");
            Directory.CreateDirectory(ordner);
            Sichern(Path.Combine(ordner, $"multinado-vor-{version ?? "update"}-{DateTime.Now:yyyyMMdd-HHmmss}.db"));
            foreach (var alt in new DirectoryInfo(ordner).GetFiles("multinado-vor-*.db").OrderByDescending(f => f.CreationTimeUtc).Skip(5))
                try { alt.Delete(); } catch (IOException) { }
        }
        using (var c = Oeffnen())
        using (var cmd = c.CreateCommand()) { cmd.CommandText = "PRAGMA journal_mode = WAL"; cmd.ExecuteNonQuery(); }
        MigrationRunner.Anwenden(this);
    }

    /// <summary>Vollständige, in sich stimmige Kopie der Datenbank (SQLite-Backup, auch während das Programm läuft).</summary>
    public void Sichern(string ziel)
    {
        if (File.Exists(ziel)) throw new IOException($"Die Datei {ziel} gibt es schon.");
        using var quelle = Oeffnen();
        var cs = new SqliteConnectionStringBuilder { DataSource = ziel, Mode = SqliteOpenMode.ReadWriteCreate, Pooling = false }.ToString();
        using var z = new SqliteConnection(cs);
        z.Open();
        quelle.BackupDatabase(z);
    }
}
