using System.Globalization;
using Microsoft.Data.Sqlite;
using Multinado.Domain;

namespace Multinado.Data;

public sealed record Einstellung(string Schluessel, string Wert, string Typ, string? Auswahl, string Gruppe, string Bezeichnung, string Hilfe);

public sealed class Konto
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Adresse { get; set; } = "";
    public string ImapServer { get; set; } = "";
    public int ImapPort { get; set; } = 993;
    public bool Ssl { get; set; } = true;
    public string Benutzer { get; set; } = "";
    public byte[]? PasswortGeschuetzt { get; set; }
    public bool Aktiv { get; set; } = true;
    public bool Vorschau { get; set; } = true;
    public string PapierkorbOrdner { get; set; } = "Multinado-Papierkorb";
}

public sealed record ProtokollEintrag(long Id, string Zeit, long? KontoId, string Absender, string Betreff, string? Datum, string Kategorie, string Aktion, string? RegelName, bool Vorschau);

static class Sql
{
    public static SqliteCommand Befehl(this SqliteConnection c, string sql, params (string, object?)[] p)
    {
        var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (k, v) in p) cmd.Parameters.AddWithValue(k, v ?? DBNull.Value);
        return cmd;
    }
    public static string? TextOderNull(this SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);
}

public sealed class EinstellungenRepository(Datenbank db)
{
    public string Text(string k)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("SELECT wert FROM einstellung WHERE schluessel = $k", ("$k", k));
        return cmd.ExecuteScalar() as string ?? throw new KeyNotFoundException($"Einstellung fehlt: {k}");
    }
    public int Ganzzahl(string k) => int.Parse(Text(k), CultureInfo.InvariantCulture);
    public bool Wahrheit(string k) => Text(k) == "1";

    public void Schreiben(string k, string wert)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("UPDATE einstellung SET wert = $w WHERE schluessel = $k", ("$k", k), ("$w", wert));
        if (cmd.ExecuteNonQuery() == 0) throw new KeyNotFoundException($"Einstellung unbekannt: {k}");
    }

    public List<Einstellung> Alle()
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("SELECT schluessel, wert, typ, auswahl, gruppe, bezeichnung, hilfe FROM einstellung ORDER BY gruppe, reihenfolge, schluessel");
        using var r = cmd.ExecuteReader();
        var l = new List<Einstellung>();
        while (r.Read()) l.Add(new(r.GetString(0), r.GetString(1), r.GetString(2), r.TextOderNull(3), r.GetString(4), r.GetString(5), r.GetString(6)));
        return l;
    }

    /// <summary>Prüft einen Wert gegen den Typ und gibt die gespeicherte Form zurück; wirft ArgumentException.</summary>
    public static string Normalisieren(Einstellung e, string wert)
    {
        wert = wert.Trim();
        switch (e.Typ)
        {
            case "ganzzahl":
                if (!int.TryParse(wert, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) || i < 0 || i > 100000)
                    throw new ArgumentException($"„{e.Bezeichnung}“: bitte eine ganze Zahl ab 0 eingeben.");
                return i.ToString(CultureInfo.InvariantCulture);
            case "wahrheit":
                return wert is "1" or "Ja" ? "1" : wert is "0" or "Nein" ? "0" : throw new ArgumentException($"„{e.Bezeichnung}“: Ja oder Nein wählen.");
            case "auswahl":
                var erlaubt = (e.Auswahl ?? "").Split('|');
                return erlaubt.Contains(wert) ? wert : throw new ArgumentException($"„{e.Bezeichnung}“: unbekannter Wert.");
            default:
                return wert;
        }
    }
}

public sealed class KontenRepository(Datenbank db)
{
    const string Spalten = "id, name, adresse, imap_server, imap_port, ssl, benutzer, passwort_geschuetzt, aktiv, vorschau, papierkorb_ordner";

    public List<Konto> Alle()
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl($"SELECT {Spalten} FROM konto ORDER BY name");
        using var r = cmd.ExecuteReader();
        var l = new List<Konto>();
        while (r.Read())
            l.Add(new Konto
            {
                Id = r.GetInt64(0), Name = r.GetString(1), Adresse = r.GetString(2), ImapServer = r.GetString(3), ImapPort = r.GetInt32(4),
                Ssl = r.GetInt64(5) == 1, Benutzer = r.GetString(6), PasswortGeschuetzt = r.IsDBNull(7) ? null : (byte[])r[7],
                Aktiv = r.GetInt64(8) == 1, Vorschau = r.GetInt64(9) == 1, PapierkorbOrdner = r.GetString(10),
            });
        return l;
    }

    public long Speichern(Konto k)
    {
        if (string.IsNullOrWhiteSpace(k.Name) || string.IsNullOrWhiteSpace(k.ImapServer) || string.IsNullOrWhiteSpace(k.Benutzer))
            throw new ArgumentException("Name, IMAP-Server und Benutzername sind Pflicht.");
        if (k.ImapPort is < 1 or > 65535) throw new ArgumentException("Der Port muss zwischen 1 und 65535 liegen.");
        using var c = db.Oeffnen();
        var p = new (string, object?)[]
        {
            ("$n", k.Name.Trim()), ("$a", k.Adresse.Trim()), ("$s", k.ImapServer.Trim()), ("$p", k.ImapPort), ("$ssl", k.Ssl ? 1 : 0),
            ("$b", k.Benutzer.Trim()), ("$pw", k.PasswortGeschuetzt), ("$akt", k.Aktiv ? 1 : 0), ("$v", k.Vorschau ? 1 : 0),
            ("$o", string.IsNullOrWhiteSpace(k.PapierkorbOrdner) ? "Multinado-Papierkorb" : k.PapierkorbOrdner.Trim()), ("$id", k.Id),
        };
        if (k.Id == 0)
        {
            using var cmd = c.Befehl("INSERT INTO konto (name, adresse, imap_server, imap_port, ssl, benutzer, passwort_geschuetzt, aktiv, vorschau, papierkorb_ordner) VALUES ($n,$a,$s,$p,$ssl,$b,$pw,$akt,$v,$o); SELECT last_insert_rowid();", p);
            k.Id = Convert.ToInt64(cmd.ExecuteScalar());
        }
        else
        {
            using var cmd = c.Befehl("UPDATE konto SET name=$n, adresse=$a, imap_server=$s, imap_port=$p, ssl=$ssl, benutzer=$b, passwort_geschuetzt=$pw, aktiv=$akt, vorschau=$v, papierkorb_ordner=$o WHERE id=$id", p);
            cmd.ExecuteNonQuery();
        }
        return k.Id;
    }

    public void Loeschen(long id)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("DELETE FROM konto WHERE id = $id", ("$id", id));
        cmd.ExecuteNonQuery();
    }
}

public sealed class RegelnRepository(Datenbank db)
{
    public List<Regel> Alle()
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("SELECT id, name, feld, vergleich, werte, kategorie, frist_tage, reihenfolge, aktiv FROM regel ORDER BY reihenfolge, id");
        using var r = cmd.ExecuteReader();
        var l = new List<Regel>();
        while (r.Read())
            l.Add(new Regel(r.GetInt64(0), r.GetString(1), Enum.Parse<Feld>(r.GetString(2)), Enum.Parse<Vergleich>(r.GetString(3)),
                Werte(r.GetString(4)), Enum.Parse<Kategorie>(r.GetString(5)), r.IsDBNull(6) ? null : r.GetInt32(6), r.GetInt32(7), r.GetInt64(8) == 1));
        return l;
    }

    public static IReadOnlyList<string> Werte(string text) =>
        text.Split('\n').Select(w => w.Trim()).Where(w => w.Length > 0).ToList();

    public long Speichern(Regel r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) throw new ArgumentException("Die Regel braucht einen Namen.");
        var ohneWerte = r.Feld is Feld.AbmeldeLink or Feld.SpamOrdner;
        if (!ohneWerte && r.Werte.Count == 0) throw new ArgumentException("Bitte mindestens einen Suchbegriff eingeben.");
        if (r.FristTage is < 0) throw new ArgumentException("Die Frist darf nicht negativ sein.");
        using var c = db.Oeffnen();
        var p = new (string, object?)[]
        {
            ("$n", r.Name.Trim()), ("$f", r.Feld.ToString()), ("$v", r.Vergleich.ToString()), ("$w", string.Join("\n", r.Werte)),
            ("$k", r.Kategorie.ToString()), ("$t", r.FristTage), ("$r", r.Reihenfolge), ("$a", r.Aktiv ? 1 : 0), ("$id", r.Id),
        };
        if (r.Id == 0)
        {
            using var cmd = c.Befehl("INSERT INTO regel (name, feld, vergleich, werte, kategorie, frist_tage, reihenfolge, aktiv) VALUES ($n,$f,$v,$w,$k,$t,$r,$a); SELECT last_insert_rowid();", p);
            return Convert.ToInt64(cmd.ExecuteScalar());
        }
        using (var cmd = c.Befehl("UPDATE regel SET name=$n, feld=$f, vergleich=$v, werte=$w, kategorie=$k, frist_tage=$t, reihenfolge=$r, aktiv=$a WHERE id=$id", p))
            cmd.ExecuteNonQuery();
        return r.Id;
    }

    public void Loeschen(long id)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("DELETE FROM regel WHERE id = $id", ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public void AktivSetzen(long id, bool aktiv)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("UPDATE regel SET aktiv = $a WHERE id = $id", ("$a", aktiv ? 1 : 0), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public void AlleAktivSetzen(bool aktiv)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("UPDATE regel SET aktiv = $a", ("$a", aktiv ? 1 : 0));
        cmd.ExecuteNonQuery();
    }
}

public sealed record LaufInfo(long Id, string Beginn, string Art, int Anzahl);

public sealed class ProtokollRepository(Datenbank db)
{
    const string Spalten = "id, zeit, konto_id, absender, betreff, datum, kategorie, aktion, regel_name, vorschau";

    public long NeuerLauf(string art = "Probelauf")
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("INSERT INTO lauf (art) VALUES ($a); SELECT last_insert_rowid();", ("$a", art));
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    public void Schreiben(long? laufId, long? kontoId, MailKopf m, Entscheidung e, bool vorschau)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("INSERT INTO protokoll (lauf_id, konto_id, absender, betreff, datum, kategorie, aktion, regel_name, vorschau) VALUES ($l,$k,$a,$b,$d,$kat,$akt,$r,$v)",
            ("$l", laufId), ("$k", kontoId), ("$a", m.Absender), ("$b", m.Betreff), ("$d", m.Datum.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)),
            ("$kat", e.Einordnung.Kategorie.ToString()), ("$akt", e.Aktion.ToString()), ("$r", e.Einordnung.Regel?.Name), ("$v", vorschau ? 1 : 0));
        cmd.ExecuteNonQuery();
    }

    static List<ProtokollEintrag> Lesen(SqliteCommand cmd)
    {
        using var r = cmd.ExecuteReader();
        var l = new List<ProtokollEintrag>();
        while (r.Read())
            l.Add(new(r.GetInt64(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetInt64(2), r.GetString(3), r.GetString(4), r.TextOderNull(5), r.GetString(6), r.GetString(7), r.TextOderNull(8), r.GetInt64(9) == 1));
        return l;
    }

    /// <summary>Der jüngste Lauf, der Einträge hat (oder null).</summary>
    public LaufInfo? LetzterLauf()
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("SELECT l.id, l.beginn, l.art, COUNT(p.id) FROM lauf l JOIN protokoll p ON p.lauf_id = l.id GROUP BY l.id ORDER BY l.id DESC LIMIT 1");
        using var r = cmd.ExecuteReader();
        return r.Read() ? new LaufInfo(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetInt32(3)) : null;
    }

    public List<ProtokollEintrag> EintraegeDesLaufs(long laufId)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl($"SELECT {Spalten} FROM protokoll WHERE lauf_id = $l ORDER BY id DESC", ("$l", laufId));
        return Lesen(cmd);
    }

    /// <summary>Ältere Einträge (id kleiner als <paramref name="vorId"/>), neueste zuerst.</summary>
    public List<ProtokollEintrag> Aeltere(long vorId, int anzahl = 500)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl($"SELECT {Spalten} FROM protokoll WHERE id < $v ORDER BY id DESC LIMIT $n", ("$v", vorId), ("$n", anzahl));
        return Lesen(cmd);
    }

    public List<ProtokollEintrag> Neueste(int anzahl = 500) => Aeltere(long.MaxValue, anzahl);

    public void Leeren()
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("DELETE FROM protokoll; DELETE FROM lauf;");
        cmd.ExecuteNonQuery();
    }
}
