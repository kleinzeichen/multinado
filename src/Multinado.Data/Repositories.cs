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
    public DateTimeOffset? LetzterAbruf { get; set; }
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
    const string Spalten = "id, name, adresse, imap_server, imap_port, ssl, benutzer, passwort_geschuetzt, aktiv, vorschau, papierkorb_ordner, letzter_abruf";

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
                LetzterAbruf = r.IsDBNull(11) ? null : MailRepository.ZeitLesen(r.GetString(11)),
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

    public void AbrufVermerken(long id, DateTimeOffset zeit)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("UPDATE konto SET letzter_abruf = $z WHERE id = $id", ("$z", MailRepository.Zeit(zeit)), ("$id", id));
        cmd.ExecuteNonQuery();
    }
}

public sealed class RegelnRepository(Datenbank db)
{
    public List<Regel> Alle()
    {
        using var c = db.Oeffnen();
        var bedingungen = new Dictionary<long, List<Bedingung>>();
        using (var cmd = c.Befehl("SELECT regel_id, feld, vergleich, werte FROM regel_bedingung ORDER BY regel_id, position, id"))
        using (var r = cmd.ExecuteReader())
            while (r.Read())
            {
                if (!bedingungen.TryGetValue(r.GetInt64(0), out var l)) bedingungen[r.GetInt64(0)] = l = [];
                l.Add(new Bedingung(Enum.Parse<Feld>(r.GetString(1)), Enum.Parse<Vergleich>(r.GetString(2)), Werte(r.GetString(3))));
            }
        var kategorien = KategorienRepository.Lesen(c).ToDictionary(k => k.Id);
        var regeln = new List<Regel>();
        using (var cmd = c.Befehl("SELECT id, name, kategorie_id, frist_tage, reihenfolge, aktiv FROM regel ORDER BY reihenfolge, id"))
        using (var r = cmd.ExecuteReader())
            while (r.Read())
                regeln.Add(new Regel(r.GetInt64(0), r.GetString(1), bedingungen.GetValueOrDefault(r.GetInt64(0)) ?? [],
                    r.IsDBNull(2) ? Kategorie.Normal : kategorien.GetValueOrDefault(r.GetInt64(2)) ?? Kategorie.Normal,
                    r.IsDBNull(3) ? null : r.GetInt32(3), r.GetInt32(4), r.GetInt64(5) == 1));
        return regeln;
    }

    public static IReadOnlyList<string> Werte(string text) =>
        text.Split('\n').Select(w => w.Trim()).Where(w => w.Length > 0).ToList();

    public long Speichern(Regel r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) throw new ArgumentException("Die Regel braucht einen Namen.");
        if (r.Bedingungen.Count == 0) throw new ArgumentException("Die Regel braucht mindestens eine Bedingung.");
        for (var i = 0; i < r.Bedingungen.Count; i++)
            if (!r.Bedingungen[i].OhneWerte && r.Bedingungen[i].Werte.Count == 0)
                throw new ArgumentException($"Bedingung {i + 1}: bitte mindestens einen Suchbegriff eingeben.");
        if (r.FristTage is < 0) throw new ArgumentException("Die Frist darf nicht negativ sein.");
        if (r.Kategorie.Id <= 0) throw new ArgumentException("Bitte eine Einordnung wählen.");
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        var p = new (string, object?)[]
        {
            ("$n", r.Name.Trim()), ("$k", r.Kategorie.Id), ("$t", r.FristTage), ("$r", r.Reihenfolge), ("$a", r.Aktiv ? 1 : 0), ("$id", r.Id),
        };
        long id = r.Id;
        if (id == 0)
        {
            using var cmd = c.Befehl("INSERT INTO regel (name, kategorie_id, frist_tage, reihenfolge, aktiv) VALUES ($n,$k,$t,$r,$a); SELECT last_insert_rowid();", p);
            id = Convert.ToInt64(cmd.ExecuteScalar());
        }
        else
        {
            using (var cmd = c.Befehl("UPDATE regel SET name=$n, kategorie_id=$k, frist_tage=$t, reihenfolge=$r, aktiv=$a WHERE id=$id", p))
                cmd.ExecuteNonQuery();
            using (var cmd = c.Befehl("DELETE FROM regel_bedingung WHERE regel_id = $id", ("$id", id)))
                cmd.ExecuteNonQuery();
        }
        for (var i = 0; i < r.Bedingungen.Count; i++)
        {
            var b = r.Bedingungen[i];
            using var cmd = c.Befehl("INSERT INTO regel_bedingung (regel_id, position, feld, vergleich, werte) VALUES ($id,$p,$f,$v,$w)",
                ("$id", id), ("$p", i), ("$f", b.Feld.ToString()), ("$v", b.Vergleich.ToString()), ("$w", string.Join("\n", b.Werte)));
            cmd.ExecuteNonQuery();
        }
        t.Commit();
        return id;
    }

    /// <summary>
    /// Setzt die Regel direkt hinter den Block der Schutzregeln am Listenanfang und nummeriert alle Regeln in Zehnerschritten neu.
    /// Wird für Korrekturen aus dem Probelauf benutzt, damit sie allen übrigen Regeln vorgehen.
    /// </summary>
    public void HinterSchutzregelnEinreihen(long id)
    {
        var alle = Alle();
        var regel = alle.Single(r => r.Id == id);
        var rest = alle.Where(r => r.Id != id).ToList();
        var schutz = rest.TakeWhile(r => r.Kategorie.Behandlung == Behandlung.Schuetzen).Count();
        // Domain-Regel: frühere Ausnahmen für einzelne Absender derselben Domain sollen weiter vorgehen, also dahinter einreihen
        var domains = regel.Bedingungen.Where(b => b.Feld == Feld.AbsenderDomain).SelectMany(b => b.Werte).Select(d => d.Trim().TrimStart('@').ToLowerInvariant()).Where(d => d.Length > 0).ToList();
        var ziel = schutz;
        if (domains.Count > 0)
            for (var i = 0; i < rest.Count; i++)
                if (rest[i].Bedingungen.Any(b => b.Feld == Feld.Absender && b.Werte.Any(w => domains.Any(d =>
                        w.EndsWith("@" + d, StringComparison.OrdinalIgnoreCase) || w.EndsWith("." + d, StringComparison.OrdinalIgnoreCase)))))
                    ziel = Math.Max(ziel, i + 1);
        rest.Insert(ziel, regel);
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        for (var i = 0; i < rest.Count; i++)
        {
            using var cmd = c.Befehl("UPDATE regel SET reihenfolge = $r WHERE id = $id", ("$r", (i + 1) * 10), ("$id", rest[i].Id));
            cmd.ExecuteNonQuery();
        }
        t.Commit();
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

/// <summary>Die Liste der Einordnungen (Name, Behandlung, Frist), vom Nutzer erweiterbar.</summary>
public sealed class KategorienRepository(Datenbank db)
{
    internal static List<Kategorie> Lesen(SqliteConnection c)
    {
        using var cmd = c.Befehl("SELECT id, name, behandlung, frist_tage, reihenfolge, beschreibung FROM kategorie ORDER BY reihenfolge, id");
        using var r = cmd.ExecuteReader();
        var l = new List<Kategorie>();
        while (r.Read())
            l.Add(new Kategorie(r.GetInt64(0), r.GetString(1), Enum.Parse<Behandlung>(r.GetString(2)), r.IsDBNull(3) ? null : r.GetInt32(3), r.GetInt32(4), r.GetString(5)));
        return l;
    }

    public List<Kategorie> Alle()
    {
        using var c = db.Oeffnen();
        return Lesen(c);
    }

    public long Speichern(Kategorie k)
    {
        if (string.IsNullOrWhiteSpace(k.Name)) throw new ArgumentException("Die Einordnung braucht einen Namen.");
        if (k.Name.Trim().Length > 60) throw new ArgumentException("Der Name ist zu lang (höchstens 60 Zeichen).");
        if (k.Behandlung == Behandlung.NachFrist && k.FristTage is null or < 0 or > 3650)
            throw new ArgumentException("Bitte eine Frist zwischen 0 und 3650 Tagen eingeben.");
        using var c = db.Oeffnen();
        using (var pruef = c.Befehl("SELECT COUNT(*) FROM kategorie WHERE name = $n COLLATE NOCASE AND id <> $id", ("$n", k.Name.Trim()), ("$id", k.Id)))
            if (Convert.ToInt64(pruef.ExecuteScalar()) > 0) throw new ArgumentException($"Es gibt schon eine Einordnung „{k.Name.Trim()}“.");
        var p = new (string, object?)[]
        {
            ("$n", k.Name.Trim()), ("$b", k.Behandlung.ToString()), ("$f", k.Behandlung == Behandlung.NachFrist ? k.FristTage : null),
            ("$r", k.Reihenfolge), ("$t", k.Beschreibung.Trim()), ("$id", k.Id),
        };
        if (k.Id == 0)
        {
            using var cmd = c.Befehl("INSERT INTO kategorie (name, behandlung, frist_tage, reihenfolge, beschreibung) VALUES ($n,$b,$f,$r,$t); SELECT last_insert_rowid();", p);
            return Convert.ToInt64(cmd.ExecuteScalar());
        }
        using (var cmd = c.Befehl("UPDATE kategorie SET name=$n, behandlung=$b, frist_tage=$f, reihenfolge=$r, beschreibung=$t WHERE id=$id", p))
            cmd.ExecuteNonQuery();
        return k.Id;
    }

    /// <summary>Wie viele Regeln diese Einordnung benutzen.</summary>
    public int Verwendungen(long id)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("SELECT COUNT(*) FROM regel WHERE kategorie_id = $id", ("$id", id));
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>Löscht eine Einordnung. Regeln, die sie benutzen, bekommen vorher <paramref name="ersatzId"/>.</summary>
    public void Loeschen(long id, long? ersatzId = null)
    {
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        long anzahl;
        using (var z = c.Befehl("SELECT COUNT(*) FROM regel WHERE kategorie_id = $id", ("$id", id))) anzahl = Convert.ToInt64(z.ExecuteScalar());
        if (anzahl > 0)
        {
            if (ersatzId is null or <= 0 || ersatzId == id) throw new ArgumentException("Diese Einordnung wird von Regeln benutzt. Bitte eine andere Einordnung als Ersatz wählen.");
            using var u = c.Befehl("UPDATE regel SET kategorie_id = $e WHERE kategorie_id = $id", ("$e", ersatzId), ("$id", id));
            u.ExecuteNonQuery();
        }
        using (var cmd = c.Befehl("DELETE FROM kategorie WHERE id = $id", ("$id", id)))
            cmd.ExecuteNonQuery();
        t.Commit();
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

    /// <summary>Viele Einträge in einer Transaktion (Einordnungen eines Abgleichs).</summary>
    public void SchreibenViele(long? laufId, IEnumerable<(long KontoId, MailKopf Kopf, Entscheidung E, bool Vorschau)> eintraege)
    {
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        using var cmd = c.Befehl("INSERT INTO protokoll (lauf_id, konto_id, absender, betreff, datum, kategorie, aktion, regel_name, vorschau) VALUES ($l,$k,$a,$b,$d,$kat,$akt,$r,$v)",
            ("$l", laufId), ("$k", 0L), ("$a", ""), ("$b", ""), ("$d", ""), ("$kat", ""), ("$akt", ""), ("$r", null), ("$v", 1));
        foreach (var (k, m, e, v) in eintraege)
        {
            cmd.Parameters["$k"].Value = k;
            cmd.Parameters["$a"].Value = m.Absender;
            cmd.Parameters["$b"].Value = m.Betreff;
            cmd.Parameters["$d"].Value = m.Datum.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            cmd.Parameters["$kat"].Value = e.Einordnung.Kategorie.Name + (e.Einordnung.DurchKi ? " (KI)" : "");
            cmd.Parameters["$akt"].Value = e.Aktion.ToString();
            cmd.Parameters["$r"].Value = (object?)e.Einordnung.Regel?.Name ?? DBNull.Value;
            cmd.Parameters["$v"].Value = v ? 1 : 0;
            cmd.ExecuteNonQuery();
        }
        t.Commit();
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

    /// <summary>Die neuesten <paramref name="anzahl"/> Einträge eines Laufs (der Rest über <see cref="Aeltere"/>).</summary>
    public List<ProtokollEintrag> EintraegeDesLaufs(long laufId, int anzahl = 500)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl($"SELECT {Spalten} FROM protokoll WHERE lauf_id = $l ORDER BY id DESC LIMIT $n", ("$l", laufId), ("$n", anzahl));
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

/// <summary>Absender und Domains, bei denen die Mail-Ansicht Bilder laden darf.</summary>
public sealed class BildFreigabeRepository(Datenbank db)
{
    public bool Erlaubt(string absender)
    {
        var a = absender.Trim();
        var domain = a.Contains('@') ? a[(a.LastIndexOf('@') + 1)..] : "";
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("SELECT art, wert FROM bild_freigabe");
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var wert = r.GetString(1);
            if (r.GetString(0) == "Absender" ? string.Equals(wert, a, StringComparison.OrdinalIgnoreCase)
                : domain.Equals(wert, StringComparison.OrdinalIgnoreCase) || domain.EndsWith("." + wert, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public void Erlauben(string art, string wert)
    {
        if (art is not ("Absender" or "Domain") || string.IsNullOrWhiteSpace(wert)) throw new ArgumentException("Ungültige Freigabe.");
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("INSERT OR IGNORE INTO bild_freigabe (art, wert) VALUES ($a, $w)", ("$a", art), ("$w", wert.Trim()));
        cmd.ExecuteNonQuery();
    }

    public List<(string Art, string Wert)> Alle()
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("SELECT art, wert FROM bild_freigabe ORDER BY art, wert");
        using var r = cmd.ExecuteReader();
        var l = new List<(string, string)>();
        while (r.Read()) l.Add((r.GetString(0), r.GetString(1)));
        return l;
    }

    public void Loeschen(string art, string wert)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("DELETE FROM bild_freigabe WHERE art = $a AND wert = $w", ("$a", art), ("$w", wert));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Entfernt alle Freigaben, die diesen Absender betreffen (Adresse und Domain).</summary>
    public void Entziehen(string absender)
    {
        var a = absender.Trim();
        var domain = a.Contains('@') ? a[(a.LastIndexOf('@') + 1)..] : "";
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("DELETE FROM bild_freigabe WHERE (art='Absender' AND wert=$a) OR (art='Domain' AND ($d = wert OR $d LIKE '%.' || wert))", ("$a", a), ("$d", domain));
        cmd.ExecuteNonQuery();
    }
}
