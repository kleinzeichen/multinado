namespace Multinado.Data;

/// <summary>
/// Wendet eingebettete Migrationen (Migrations/NNN_name.sql) nach Dateiname sortiert an.
/// Je Migration eine Transaktion; Fehler brechen ab.
/// </summary>
public static class MigrationRunner
{
    static IEnumerable<string> Namen()
    {
        const string marke = ".Migrations.";
        return typeof(MigrationRunner).Assembly.GetManifestResourceNames().Where(n => n.Contains(marke) && n.EndsWith(".sql"))
            .Select(n => n[(n.IndexOf(marke, StringComparison.Ordinal) + marke.Length)..]);
    }

    /// <summary>Anzahl der noch nicht angewendeten Migrationen (0 bei aktueller Datenbank).</summary>
    public static int Offen(Datenbank db)
    {
        using var c = db.Oeffnen();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='_schema_migrationen'";
        if (cmd.ExecuteScalar() is null) return Namen().Count();
        cmd.CommandText = "SELECT dateiname FROM _schema_migrationen";
        var bekannt = new HashSet<string>();
        using (var r = cmd.ExecuteReader()) while (r.Read()) bekannt.Add(r.GetString(0));
        return Namen().Count(n => !bekannt.Contains(n));
    }

    public static IReadOnlyList<string> Anwenden(Datenbank db)
    {
        var angewendet = new List<string>();
        using var c = db.Oeffnen();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS _schema_migrationen (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    dateiname TEXT NOT NULL UNIQUE,
                    angewendet_am TEXT NOT NULL DEFAULT (datetime('now')));
                """;
            cmd.ExecuteNonQuery();
        }
        var bekannt = new HashSet<string>();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT dateiname FROM _schema_migrationen";
            using var r = cmd.ExecuteReader();
            while (r.Read()) bekannt.Add(r.GetString(0));
        }
        var asm = typeof(MigrationRunner).Assembly;
        const string marke = ".Migrations.";
        foreach (var res in asm.GetManifestResourceNames().Where(n => n.Contains(marke) && n.EndsWith(".sql")).OrderBy(n => n, StringComparer.Ordinal))
        {
            var name = res[(res.IndexOf(marke, StringComparison.Ordinal) + marke.Length)..];
            if (bekannt.Contains(name)) continue;
            string sql;
            using (var s = asm.GetManifestResourceStream(res)!)
            using (var sr = new StreamReader(s)) sql = sr.ReadToEnd();
            using var tx = c.BeginTransaction();
            try
            {
                using (var cmd = c.CreateCommand()) { cmd.Transaction = tx; cmd.CommandText = sql; cmd.ExecuteNonQuery(); }
                using (var cmd = c.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = "INSERT INTO _schema_migrationen (dateiname) VALUES ($n)";
                    cmd.Parameters.AddWithValue("$n", name);
                    cmd.ExecuteNonQuery();
                }
                tx.Commit();
                angewendet.Add(name);
            }
            catch (Exception ex)
            {
                tx.Rollback();
                throw new InvalidOperationException($"Migration {name} fehlgeschlagen: {ex.Message}", ex);
            }
        }
        return angewendet;
    }
}
