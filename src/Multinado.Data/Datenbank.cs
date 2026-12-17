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
        if (Schreibsperre)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "PRAGMA query_only = ON";
            cmd.ExecuteNonQuery();
        }
        return c;
    }

    public void Initialisieren() => MigrationRunner.Anwenden(this);
}
