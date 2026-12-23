using System.Globalization;
using Microsoft.Data.Sqlite;
using Multinado.Domain;

namespace Multinado.Data;

/// <summary>Eine Mail aus dem lokalen Bestand (nur Kopfdaten und kurzer Auszug).</summary>
public sealed record GespeicherteMail(
    long Id, long KontoId, string Ordner, uint Uid, MailKopf Kopf,
    bool Papierkorb, DateTimeOffset? PapierkorbSeit, bool Erledigt, long? KiKategorieId, bool KiGefragt, string? Protokolliert)
{
    /// <summary>Der Nutzer hat die Mail in einem anderen Mailprogramm aus dem Multinado-Papierkorb zurückgeholt: nicht erneut aufräumen.</summary>
    public bool VomNutzerZurueck { get; init; }
}

/// <summary>Stand eines Ordners auf dem Server beim letzten Abgleich.</summary>
public sealed record OrdnerStand(long KontoId, string Ordner, uint UidValidity, int Gesamt);

/// <summary>
/// Lokaler Mailbestand je Postfach und Ordner. Enthält nur, was zum Einordnen nötig ist; die Mail selbst bleibt auf dem Server.
/// Schreibvorgänge mit vielen Zeilen laufen in einer Transaktion.
/// </summary>
public sealed class MailRepository(Datenbank db)
{
    public static string Zeit(DateTimeOffset d) => d.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    public static DateTimeOffset ZeitLesen(string s) =>
        DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var d) ? d : DateTimeOffset.MinValue;

    const string Spalten = "id, konto_id, ordner, uid, absender, betreff, datum, auszug, abmeldelink, spam, papierkorb, papierkorb_seit, kennzeichen, erledigt, ki_kategorie_id, ki_gefragt, protokolliert, message_id, vom_nutzer_zurueck";

    static GespeicherteMail Lesen(SqliteDataReader r)
    {
        var kennzeichen = r.GetString(12);
        var kopf = new MailKopf(r.GetString(4), r.GetString(5), ZeitLesen(r.GetString(6)), r.GetString(7),
            HatAbmeldeLink: r.GetInt64(8) == 1, ImSpamOrdner: r.GetInt64(9) == 1,
            Kennzeichen: kennzeichen.Length == 0 ? [] : kennzeichen.Split('\n'), MessageId: r.GetString(17));
        return new GespeicherteMail(r.GetInt64(0), r.GetInt64(1), r.GetString(2), (uint)r.GetInt64(3), kopf,
            r.GetInt64(10) == 1, r.IsDBNull(11) ? null : ZeitLesen(r.GetString(11)), r.GetInt64(13) == 1,
            r.IsDBNull(14) ? null : r.GetInt64(14), r.GetInt64(15) == 1, r.IsDBNull(16) ? null : r.GetString(16)) { VomNutzerZurueck = r.GetInt64(18) == 1 };
    }

    /// <summary>Alle Mails (optional nur eines Postfachs), neueste zuerst.</summary>
    public List<GespeicherteMail> Alle(long? kontoId = null)
    {
        using var c = db.Oeffnen();
        using var cmd = kontoId is null
            ? c.Befehl($"SELECT {Spalten} FROM mail ORDER BY datum DESC")
            : c.Befehl($"SELECT {Spalten} FROM mail WHERE konto_id = $k ORDER BY datum DESC", ("$k", kontoId));
        using var r = cmd.ExecuteReader();
        var l = new List<GespeicherteMail>();
        while (r.Read()) l.Add(Lesen(r));
        return l;
    }

    public GespeicherteMail? Holen(long id)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl($"SELECT {Spalten} FROM mail WHERE id = $id", ("$id", id));
        using var r = cmd.ExecuteReader();
        return r.Read() ? Lesen(r) : null;
    }

    public HashSet<uint> Uids(long kontoId, string ordner)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("SELECT uid FROM mail WHERE konto_id = $k AND ordner = $o", ("$k", kontoId), ("$o", ordner));
        using var r = cmd.ExecuteReader();
        var h = new HashSet<uint>();
        while (r.Read()) h.Add((uint)r.GetInt64(0));
        return h;
    }

    public OrdnerStand? Stand(long kontoId, string ordner)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("SELECT uidvalidity, gesamt FROM ordner_stand WHERE konto_id = $k AND ordner = $o", ("$k", kontoId), ("$o", ordner));
        using var r = cmd.ExecuteReader();
        return r.Read() ? new OrdnerStand(kontoId, ordner, (uint)r.GetInt64(0), r.GetInt32(1)) : null;
    }

    public void StandSetzen(long kontoId, string ordner, uint uidValidity, int gesamt)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("INSERT INTO ordner_stand (konto_id, ordner, uidvalidity, gesamt) VALUES ($k,$o,$v,$g) " +
            "ON CONFLICT (konto_id, ordner) DO UPDATE SET uidvalidity = excluded.uidvalidity, gesamt = excluded.gesamt",
            ("$k", kontoId), ("$o", ordner), ("$v", (long)uidValidity), ("$g", gesamt));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Ordner, die beim letzten Abgleich nicht mehr vorkamen, samt ihren Mails vergessen.</summary>
    /// <returns>Anzahl vergessener Mails.</returns>
    public int AndereOrdnerVergessen(long kontoId, IReadOnlyCollection<string> ordner)
    {
        var anzahl = 0;
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        var bekannt = new List<string>();
        using (var cmd = c.Befehl("SELECT DISTINCT ordner FROM mail WHERE konto_id = $k UNION SELECT ordner FROM ordner_stand WHERE konto_id = $k", ("$k", kontoId)))
        using (var r = cmd.ExecuteReader())
            while (r.Read()) bekannt.Add(r.GetString(0));
        foreach (var o in bekannt.Where(o => !ordner.Contains(o)))
        {
            using (var d = c.Befehl("DELETE FROM mail WHERE konto_id = $k AND ordner = $o", ("$k", kontoId), ("$o", o))) anzahl += d.ExecuteNonQuery();
            using (var d = c.Befehl("DELETE FROM ordner_stand WHERE konto_id = $k AND ordner = $o", ("$k", kontoId), ("$o", o))) d.ExecuteNonQuery();
        }
        t.Commit();
        return anzahl;
    }

    public int OrdnerLeeren(long kontoId, string ordner)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("DELETE FROM mail WHERE konto_id = $k AND ordner = $o", ("$k", kontoId), ("$o", ordner));
        return cmd.ExecuteNonQuery();
    }

    public void Entfernen(long kontoId, string ordner, IEnumerable<uint> uids)
    {
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        using var cmd = c.Befehl("DELETE FROM mail WHERE konto_id = $k AND ordner = $o AND uid = $u", ("$k", kontoId), ("$o", ordner), ("$u", 0L));
        foreach (var u in uids) { cmd.Parameters["$u"].Value = (long)u; cmd.ExecuteNonQuery(); }
        t.Commit();
    }

    /// <summary>Neue Mails eines Ordners übernehmen. <paramref name="papierkorb"/> = Ordner ist der Multinado-Papierkorb (Eingang dort = jetzt).</summary>
    public void Einfuegen(long kontoId, IEnumerable<PostfachMail> mails, bool papierkorb, DateTimeOffset jetzt)
    {
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        long vorher;
        using (var mx = c.Befehl("SELECT COALESCE(MAX(id), 0) FROM mail")) vorher = (long)mx.ExecuteScalar()!;
        using var cmd = c.Befehl("INSERT OR IGNORE INTO mail (konto_id, ordner, uid, absender, betreff, datum, auszug, abmeldelink, spam, papierkorb, papierkorb_seit, kennzeichen, message_id) " +
            "VALUES ($k,$o,$u,$a,$b,$d,$x,$l,$s,$p,$ps,$kz,$mid)",
            ("$k", kontoId), ("$o", ""), ("$u", 0L), ("$a", ""), ("$b", ""), ("$d", ""), ("$x", ""), ("$l", 0), ("$s", 0), ("$p", papierkorb ? 1 : 0),
            ("$ps", papierkorb ? Zeit(jetzt) : null), ("$kz", ""), ("$mid", ""));
        foreach (var m in mails)
        {
            cmd.Parameters["$o"].Value = m.Ordner;
            cmd.Parameters["$u"].Value = (long)m.Uid;
            cmd.Parameters["$a"].Value = m.Kopf.Absender;
            cmd.Parameters["$b"].Value = m.Kopf.Betreff;
            cmd.Parameters["$d"].Value = Zeit(m.Kopf.Datum);
            cmd.Parameters["$x"].Value = m.Kopf.Text;
            cmd.Parameters["$l"].Value = m.Kopf.HatAbmeldeLink ? 1 : 0;
            cmd.Parameters["$s"].Value = m.Kopf.ImSpamOrdner ? 1 : 0;
            cmd.Parameters["$kz"].Value = string.Join("\n", m.Kopf.Kennzeichen ?? []);
            cmd.Parameters["$mid"].Value = m.Kopf.MessageId;
            cmd.ExecuteNonQuery();
        }
        if (!papierkorb)
        {
            // Taucht eine Mail, die Multinado in den Papierkorb verschoben hat, neu außerhalb davon auf, hat der Nutzer sie zurückgeholt (nur gerade eingefügte Zeilen)
            using var z = c.Befehl("UPDATE mail SET vom_nutzer_zurueck = 1 WHERE id > $v AND konto_id = $k AND papierkorb = 0 AND message_id <> '' " +
                "AND message_id IN (SELECT message_id FROM verschoben_merker WHERE konto_id = $k)", ("$k", kontoId), ("$v", vorher));
            z.ExecuteNonQuery();
            using var d = c.Befehl("DELETE FROM verschoben_merker WHERE konto_id = $k AND message_id IN (SELECT message_id FROM mail WHERE konto_id = $k AND vom_nutzer_zurueck = 1)", ("$k", kontoId));
            d.ExecuteNonQuery();
        }
        t.Commit();
    }

    public void PapierkorbMerken(long kontoId, DateTimeOffset jetzt)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("INSERT OR IGNORE INTO verschoben_merker (konto_id, message_id, seit) SELECT konto_id, message_id, $s FROM mail " +
            "WHERE konto_id = $k AND papierkorb = 1 AND message_id NOT IN ('', '-')", ("$k", kontoId), ("$s", Zeit(jetzt)));
        cmd.ExecuteNonQuery();
        using var alt = c.Befehl("DELETE FROM verschoben_merker WHERE seit < $grenze", ("$grenze", Zeit(jetzt.AddDays(-365))));
        alt.ExecuteNonQuery();
    }

    public List<uint> UidsOhneMessageId(long kontoId, string ordner)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("SELECT uid FROM mail WHERE konto_id = $k AND ordner = $o AND message_id = ''", ("$k", kontoId), ("$o", ordner));
        using var r = cmd.ExecuteReader();
        var l = new List<uint>();
        while (r.Read()) l.Add((uint)r.GetInt64(0));
        return l;
    }

    /// <summary>Trägt nachgeladene Message-IDs ein. Mails ohne Message-ID beim Server bekommen „-“, damit nicht ständig erneut gefragt wird.</summary>
    public void MessageIdsSetzen(long kontoId, string ordner, IReadOnlyDictionary<uint, string> ids)
    {
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        using var cmd = c.Befehl("UPDATE mail SET message_id = $m WHERE konto_id = $k AND ordner = $o AND uid = $u AND message_id = ''", ("$m", ""), ("$k", kontoId), ("$o", ordner), ("$u", 0L));
        foreach (var u in UidsOhneMessageIdIn(c, kontoId, ordner))
        {
            cmd.Parameters["$m"].Value = ids.TryGetValue(u, out var m) ? m : "-";
            cmd.Parameters["$u"].Value = (long)u;
            cmd.ExecuteNonQuery();
        }
        t.Commit();
    }

    static List<uint> UidsOhneMessageIdIn(SqliteConnection c, long kontoId, string ordner)
    {
        using var cmd = c.Befehl("SELECT uid FROM mail WHERE konto_id = $k AND ordner = $o AND message_id = ''", ("$k", kontoId), ("$o", ordner));
        using var r = cmd.ExecuteReader();
        var l = new List<uint>();
        while (r.Read()) l.Add((uint)r.GetInt64(0));
        return l;
    }

    /// <summary>Merkt sich die Kennungen von Mails, die Multinado in den Papierkorb verschiebt (ältere Merker als ein Jahr fallen weg).</summary>
    public void VerschiebenMerken(long kontoId, IEnumerable<string> messageIds, DateTimeOffset jetzt)
    {
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        using var cmd = c.Befehl("INSERT OR REPLACE INTO verschoben_merker (konto_id, message_id, seit) VALUES ($k, $m, $s)", ("$k", kontoId), ("$m", ""), ("$s", Zeit(jetzt)));
        foreach (var m in messageIds.Where(m => m.Length > 0 && m != "-")) { cmd.Parameters["$m"].Value = m; cmd.ExecuteNonQuery(); }
        using var alt = c.Befehl("DELETE FROM verschoben_merker WHERE seit < $grenze", ("$grenze", Zeit(jetzt.AddDays(-365))));
        alt.ExecuteNonQuery();
        t.Commit();
    }

    /// <summary>Kennzeichen bekannter Mails mit dem Server abgleichen (z. B. „behalten“, nachträglich in einem anderen Mailprogramm gesetzt).</summary>
    /// <returns>Anzahl geänderter Mails.</returns>
    /// <param name="lokalBehalten">Kennzeichen, das Multinado selbst vergibt und lokal behält, auch wenn der Server es nicht speichern konnte (dann trägt die Mail stattdessen ein Fähnchen).</param>
    public int KennzeichenAbgleichen(long kontoId, string ordner, IReadOnlyDictionary<uint, IReadOnlyList<string>> server, string? lokalBehalten = null)
    {
        var geaendert = 0;
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        var lokal = new Dictionary<uint, string>();
        using (var q = c.Befehl("SELECT uid, kennzeichen FROM mail WHERE konto_id = $k AND ordner = $o", ("$k", kontoId), ("$o", ordner)))
        using (var r = q.ExecuteReader())
            while (r.Read()) lokal[(uint)r.GetInt64(0)] = r.GetString(1);
        using var cmd = c.Befehl("UPDATE mail SET kennzeichen = $kz WHERE konto_id = $k AND ordner = $o AND uid = $u", ("$kz", ""), ("$k", kontoId), ("$o", ordner), ("$u", 0L));
        foreach (var (uid, liste) in server)
        {
            if (!lokal.TryGetValue(uid, out var alt)) continue;
            var l = liste.ToList();
            if (lokalBehalten is not null && alt.Split('\n').Contains(lokalBehalten, StringComparer.OrdinalIgnoreCase) && !l.Contains(lokalBehalten, StringComparer.OrdinalIgnoreCase)) l.Add(lokalBehalten);
            var neu = string.Join("\n", l);
            if (neu == alt) continue;
            cmd.Parameters["$kz"].Value = neu;
            cmd.Parameters["$u"].Value = (long)uid;
            geaendert += cmd.ExecuteNonQuery();
        }
        t.Commit();
        return geaendert;
    }

    public void ErledigtSetzen(long id, bool erledigt)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("UPDATE mail SET erledigt = $e WHERE id = $id", ("$e", erledigt ? 1 : 0), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    /// <summary>KI-Ergebnis merken (null = KI hat keine passende Einordnung gefunden), damit jede Mail nur einmal gefragt wird.</summary>
    public void KiSetzen(IEnumerable<(long Id, long? KategorieId)> ergebnisse)
    {
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        using var cmd = c.Befehl("UPDATE mail SET ki_kategorie_id = $k, ki_gefragt = 1 WHERE id = $id", ("$k", null), ("$id", 0L));
        foreach (var (id, k) in ergebnisse) { cmd.Parameters["$k"].Value = (object?)k ?? DBNull.Value; cmd.Parameters["$id"].Value = id; cmd.ExecuteNonQuery(); }
        t.Commit();
    }

    /// <summary>Ergänzt lokal ein Kennzeichen (nach dem Markieren auf dem Server), damit nicht erneut markiert wird.</summary>
    public void KennzeichenErgaenzen(IEnumerable<long> ids, string kennzeichen)
    {
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        using var cmd = c.Befehl("UPDATE mail SET kennzeichen = CASE WHEN kennzeichen = '' THEN $k ELSE kennzeichen || char(10) || $k END WHERE id = $id", ("$k", kennzeichen), ("$id", 0L));
        foreach (var id in ids) { cmd.Parameters["$id"].Value = id; cmd.ExecuteNonQuery(); }
        t.Commit();
    }

    /// <summary>Fehlversuch der KI für diese Mails zählen (ki_gefragt -1, -2 …); ab dem dritten gilt die Mail als gefragt, damit ein kaputter Stapel nicht ewig Kosten verursacht.</summary>
    public void KiFehlversuch(IEnumerable<long> ids)
    {
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        using var cmd = c.Befehl("UPDATE mail SET ki_gefragt = CASE WHEN ki_gefragt <= -2 THEN 1 ELSE ki_gefragt - 1 END WHERE id = $id AND ki_gefragt <> 1", ("$id", 0L));
        foreach (var id in ids) { cmd.Parameters["$id"].Value = id; cmd.ExecuteNonQuery(); }
        t.Commit();
    }

    /// <summary>Alle KI-Ergebnisse vergessen (z. B. nach Wechsel des Anbieters oder Änderung der Einordnungen).</summary>
    public void KiZuruecksetzen()
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("UPDATE mail SET ki_kategorie_id = NULL, ki_gefragt = 0");
        cmd.ExecuteNonQuery();
    }

    public void ProtokolliertSetzen(IEnumerable<(long Id, string Stand)> staende)
    {
        using var c = db.Oeffnen();
        using var t = c.BeginTransaction();
        using var cmd = c.Befehl("UPDATE mail SET protokolliert = $s WHERE id = $id", ("$s", ""), ("$id", 0L));
        foreach (var (id, st) in staende) { cmd.Parameters["$s"].Value = st; cmd.Parameters["$id"].Value = id; cmd.ExecuteNonQuery(); }
        t.Commit();
    }

    /// <summary>Anzahl Mails im lokalen Bestand und laut Server je Postfach.</summary>
    /// <summary>Höchste vergebene Id (0 bei leerem Bestand); neue Mails haben größere Ids.</summary>
    public long MaxId()
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("SELECT COALESCE(MAX(id), 0) FROM mail");
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    public Dictionary<long, (int Lokal, int Server)> Fortschritt()
    {
        using var c = db.Oeffnen();
        var d = new Dictionary<long, (int, int)>();
        using (var cmd = c.Befehl("SELECT konto_id, COUNT(*) FROM mail GROUP BY konto_id"))
        using (var r = cmd.ExecuteReader())
            while (r.Read()) d[r.GetInt64(0)] = (r.GetInt32(1), 0);
        using (var cmd = c.Befehl("SELECT konto_id, SUM(gesamt) FROM ordner_stand GROUP BY konto_id"))
        using (var r = cmd.ExecuteReader())
            while (r.Read()) d[r.GetInt64(0)] = (d.GetValueOrDefault(r.GetInt64(0)).Item1, r.GetInt32(1));
        return d;
    }

    /// <summary>Den ganzen lokalen Bestand eines Postfachs vergessen (Mails auf dem Server bleiben unberührt).</summary>
    public void KontoVergessen(long kontoId)
    {
        using var c = db.Oeffnen();
        using var cmd = c.Befehl("DELETE FROM mail WHERE konto_id = $k; DELETE FROM ordner_stand WHERE konto_id = $k; DELETE FROM verschoben_merker WHERE konto_id = $k;", ("$k", kontoId));
        cmd.ExecuteNonQuery();
    }
}
