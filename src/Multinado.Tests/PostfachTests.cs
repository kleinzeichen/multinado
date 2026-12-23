using Microsoft.Data.Sqlite;
using Multinado.Data;
using Multinado.Domain;
using Multinado.Mail;

namespace Multinado.Tests;

/// <summary>Postfach im Speicher: Verschieben und Löschen werden nur hiermit geprüft, nie an echten Mails.</summary>
sealed class TestPostfach : IPostfachVerbindung
{
    public sealed class Ordner(OrdnerArt art)
    {
        public OrdnerArt Art = art;
        public uint Validity = 1;
        public uint NaechsteUid = 1;
        public SortedDictionary<uint, MailKopf> Mails = [];
        public uint Ablegen(MailKopf m) { var u = NaechsteUid++; Mails[u] = m; return u; }
    }

    public readonly Dictionary<string, Ordner> Ordnerliste = new() { ["INBOX"] = new(OrdnerArt.Posteingang), ["Spam"] = new(OrdnerArt.Spam) };
    public int KopfAbrufe;
    public List<string> Loeschungen = [];

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public Task<IReadOnlyList<OrdnerInfo>> OrdnerAsync(string papierkorbName, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<OrdnerInfo>>(Ordnerliste.Select(o => new OrdnerInfo(o.Key, o.Value.Art)).ToList());

    public Task<(uint UidValidity, IReadOnlyList<uint> Uids)> UidsAsync(string ordner, CancellationToken ct) =>
        Task.FromResult<(uint, IReadOnlyList<uint>)>((Ordnerliste[ordner].Validity, Ordnerliste[ordner].Mails.Keys.ToList()));

    public Task<IReadOnlyList<PostfachMail>> KoepfeAsync(string ordner, bool spam, IReadOnlyList<uint> uids, CancellationToken ct)
    {
        KopfAbrufe++;
        var o = Ordnerliste[ordner];
        return Task.FromResult<IReadOnlyList<PostfachMail>>(uids.Where(o.Mails.ContainsKey).Select(u => new PostfachMail(ordner, u, o.Mails[u] with { ImSpamOrdner = spam })).ToList());
    }

    public Task<string> PapierkorbAnlegenAsync(string name, CancellationToken ct)
    {
        Ordnerliste.TryAdd(name, new Ordner(OrdnerArt.Papierkorb));
        return Task.FromResult(name);
    }

    public Task VerschiebenAsync(string von, IReadOnlyList<uint> uids, string nach, CancellationToken ct)
    {
        foreach (var u in uids)
        {
            var m = Ordnerliste[von].Mails[u];
            Ordnerliste[von].Mails.Remove(u);
            Ordnerliste[nach].Ablegen(m);
        }
        return Task.CompletedTask;
    }

    public List<string> Markierungen = [];
    public Task<IReadOnlyDictionary<uint, string>> MessageIdsAsync(string ordner, IReadOnlyList<uint> uids, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<uint, string>>(uids.Where(Ordnerliste[ordner].Mails.ContainsKey).Where(u => Ordnerliste[ordner].Mails[u].MessageId.Length > 0)
            .ToDictionary(u => u, u => Ordnerliste[ordner].Mails[u].MessageId));
    public Task<IReadOnlyDictionary<uint, IReadOnlyList<string>>> KennzeichenAsync(string ordner, IReadOnlyList<uint> uids, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<uint, IReadOnlyList<string>>>(uids.Where(Ordnerliste[ordner].Mails.ContainsKey)
            .ToDictionary(u => u, u => (IReadOnlyList<string>)(Ordnerliste[ordner].Mails[u].Kennzeichen ?? [])));
    public Task MarkierenAsync(string ordner, IReadOnlyList<uint> uids, string kennzeichen, CancellationToken ct)
    {
        foreach (var u in uids)
        {
            var m = Ordnerliste[ordner].Mails[u];
            Ordnerliste[ordner].Mails[u] = m with { Kennzeichen = [.. m.Kennzeichen ?? [], kennzeichen] };
            Markierungen.Add($"{ordner}:{u}");
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<uint>> EndgueltigLoeschenAsync(string ordner, IReadOnlyList<uint> uids, CancellationToken ct)
    {
        foreach (var u in uids) { Loeschungen.Add($"{ordner}:{u}"); Ordnerliste[ordner].Mails.Remove(u); }
        return Task.FromResult(uids);
    }
}

public sealed class PostfachTests : IDisposable
{
    const string Korb = "Multinado-Papierkorb";
    readonly string _pfad = Path.Combine(Path.GetTempPath(), $"multinado-test-{Guid.NewGuid():N}.db");
    readonly Datenbank _db;
    readonly MailRepository _mails;
    readonly long _konto;
    static readonly DateTimeOffset Jetzt = DateTimeOffset.Now;

    public PostfachTests()
    {
        _db = new Datenbank(_pfad);
        _db.Initialisieren();
        _mails = new MailRepository(_db);
        _konto = new KontenRepository(_db).Speichern(new Konto { Name = "Test", ImapServer = "imap.test.invalid", Benutzer = "t" });
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (var f in new[] { _pfad, _pfad + "-wal", _pfad + "-shm" }) try { File.Delete(f); } catch { }
    }

    static MailKopf M(string absender, string betreff, int tageAlt = 0, bool abmelde = false) => new(absender, betreff, Jetzt.AddDays(-tageAlt), "Text", abmelde);

    [Fact]
    public async Task Bestand_wird_schrittweise_von_oben_eingelesen()
    {
        var p = new TestPostfach();
        for (var i = 0; i < 2500; i++) p.Ordnerliste["INBOX"].Ablegen(M($"a{i}@x.de", $"Mail {i}", 2500 - i));
        for (var i = 0; i < 30; i++) p.Ordnerliste["Spam"].Ablegen(M($"s{i}@spam.de", "Spam"));
        var e = await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        Assert.Equal(1000, e.Neu);
        Assert.Equal(1530, e.Offen);
        var bestand = _mails.Alle(_konto);
        Assert.Equal(1000, bestand.Count);
        // Posteingang lückenlos von der höchsten UID abwärts
        var inbox = bestand.Where(m => m.Ordner == "INBOX").Select(m => m.Uid).OrderDescending().ToList();
        Assert.Equal(Enumerable.Range((int)(2501 - inbox.Count), inbox.Count).Select(i => (uint)i).OrderDescending(), inbox);
        Assert.All(bestand.Where(m => m.Ordner == "Spam"), m => Assert.True(m.Kopf.ImSpamOrdner));
        while ((e = await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default)).Offen > 0) { }
        Assert.Equal(2530, _mails.Alle(_konto).Count);
        Assert.Equal((2530, 2530), _mails.Fortschritt()[_konto]);
        // nichts Neues: kein weiterer Kopfabruf
        var abrufe = p.KopfAbrufe;
        e = await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        Assert.Equal(0, e.Neu);
        Assert.Equal(abrufe, p.KopfAbrufe);
    }

    [Fact]
    public async Task Auf_dem_Server_entfernte_Mails_verschwinden_und_neue_UIDVALIDITY_liest_neu_ein()
    {
        var p = new TestPostfach();
        for (var i = 0; i < 10; i++) p.Ordnerliste["INBOX"].Ablegen(M($"a{i}@x.de", "x"));
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        p.Ordnerliste["INBOX"].Mails.Remove(3);
        p.Ordnerliste["INBOX"].Mails.Remove(4);
        var e = await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        Assert.Equal(2, e.Entfernt);
        Assert.Equal(8, _mails.Alle(_konto).Count);
        p.Ordnerliste["INBOX"].Validity = 99;
        e = await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        Assert.Equal(8, e.Neu);
        Assert.Equal(8, _mails.Alle(_konto).Count);
    }

    [Fact]
    public async Task Ausfuehren_verschiebt_nur_Kandidaten_und_loescht_nur_im_Papierkorb()
    {
        var p = new TestPostfach();
        p.Ordnerliste["INBOX"].Ablegen(M("chef@firma.de", "Ihre Rechnung"));
        p.Ordnerliste["INBOX"].Ablegen(M("werbung@spam.de", "Angebot"));
        p.Ordnerliste["INBOX"].Ablegen(M("news@shop.de", "News", 10, abmelde: true));
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        var bestand = _mails.Alle(_konto);
        var weg = bestand.Where(m => m.Kopf.Absender != "chef@firma.de").ToList();
        // Versuch, eine Mail außerhalb des Papierkorbs endgültig zu löschen, wird ignoriert
        var r = await Ausfuehrung.AusfuehrenAsync(p, _mails, _konto, Korb, weg, bestand, [], default);
        Assert.Equal(2, r.Verschoben);
        Assert.Equal(0, r.Geloescht);
        Assert.Empty(p.Loeschungen);
        Assert.Single(p.Ordnerliste["INBOX"].Mails);
        Assert.Equal(2, p.Ordnerliste[Korb].Mails.Count);

        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        var imKorb = _mails.Alle(_konto).Where(m => m.Papierkorb).ToList();
        Assert.Equal(2, imKorb.Count);
        Assert.All(imKorb, m => Assert.NotNull(m.PapierkorbSeit));
        // eine zurückholen, die andere endgültig löschen
        var zurueck = imKorb.Single(m => m.Kopf.Absender == "news@shop.de");
        var loeschen = imKorb.Single(m => m.Kopf.Absender == "werbung@spam.de");
        r = await Ausfuehrung.AusfuehrenAsync(p, _mails, _konto, Korb, [], [loeschen], [zurueck], default);
        Assert.Equal((0, 1, 1), (r.Verschoben, r.Geloescht, r.Zurueck));
        Assert.Equal([$"{Korb}:{loeschen.Uid}"], p.Loeschungen);
        Assert.Equal(2, p.Ordnerliste["INBOX"].Mails.Count);
        Assert.Empty(p.Ordnerliste[Korb].Mails);
    }

    [Fact]
    public void Bewertung_Papierkorbfrist_und_KI()
    {
        var kat = new KategorienRepository(_db).Alle().ToDictionary(k => k.Id);
        var regeln = new RegelnRepository(_db).Alle();
        GespeicherteMail G(MailKopf k, bool korb = false, int seitTagen = 0, long? ki = null) =>
            new(1, _konto, korb ? Korb : "INBOX", 1, k, korb, korb ? Jetzt.AddDays(-seitTagen) : null, false, ki, ki is not null, null);
        Assert.Equal(Aktion.ImPapierkorb, Bewertung.Entscheiden(G(M("a@b.de", "x"), true, 29), regeln, kat, Jetzt, 30, false).Aktion);
        Assert.Equal(Aktion.Loeschen, Bewertung.Entscheiden(G(M("a@b.de", "x"), true, 30), regeln, kat, Jetzt, 30, false).Aktion);
        Assert.Equal(Aktion.ImPapierkorb, Bewertung.Entscheiden(G(M("a@b.de", "x"), true, 999), regeln, kat, Jetzt, 0, false).Aktion);
        // KI nur, wenn keine Regel greift; aufräumen nur mit Erlaubnis
        var ohneRegel = M("privat@b.de", "Hallo");
        var ki = Bewertung.Entscheiden(G(ohneRegel, ki: Kategorie.Unerwuenscht.Id), regeln, kat, Jetzt, 30, false);
        Assert.True(ki.Einordnung.DurchKi);
        Assert.Equal(Aktion.Behalten, ki.Aktion);
        Assert.Equal(Aktion.InPapierkorb, Bewertung.Entscheiden(G(ohneRegel, ki: Kategorie.Unerwuenscht.Id), regeln, kat, Jetzt, 30, true).Aktion);
        Assert.Equal(Aktion.Vorlegen, Bewertung.Entscheiden(G(ohneRegel, ki: Kategorie.Wichtig.Id), regeln, kat, Jetzt, 30, false).Aktion);
        var rechnung = Bewertung.Entscheiden(G(M("x@y.de", "Rechnung 1"), ki: Kategorie.Unerwuenscht.Id), regeln, kat, Jetzt, 30, true);
        Assert.False(rechnung.Einordnung.DurchKi);
        Assert.Equal(Aktion.Vorlegen, rechnung.Aktion);
    }

    [Fact]
    public void Einordnungen_anlegen_aendern_und_mit_Ersatz_loeschen()
    {
        var repo = new KategorienRepository(_db);
        var regeln = new RegelnRepository(_db);
        var id = repo.Speichern(new Kategorie(0, "Vereinspost", Behandlung.NachFrist, 14, 70));
        Assert.Throws<ArgumentException>(() => repo.Speichern(new Kategorie(0, "vereinspost", Behandlung.Behalten)));
        Assert.Throws<ArgumentException>(() => repo.Speichern(new Kategorie(0, "Ohne Frist", Behandlung.NachFrist)));
        var regelId = regeln.Speichern(new Regel(0, "Verein", Feld.AbsenderDomain, Vergleich.EndetMit, ["verein.de"], new Kategorie(id, "", Behandlung.NachFrist)));
        var r = regeln.Alle().Single(x => x.Id == regelId);
        Assert.Equal("Vereinspost", r.Kategorie.Name);
        Assert.Equal(14, r.Kategorie.FristTage);
        var e = Regelwerk.Entscheiden(new MailKopf("info@verein.de", "Treffen", Jetzt.AddDays(-13)), [r], Jetzt);
        Assert.Equal(Aktion.Abwarten, e.Aktion);
        Assert.Throws<ArgumentException>(() => repo.Loeschen(id));
        repo.Loeschen(id, Kategorie.Newsletter.Id);
        Assert.Equal(Kategorie.Newsletter.Id, regeln.Alle().Single(x => x.Id == regelId).Kategorie.Id);
        Assert.DoesNotContain(repo.Alle(), k => k.Id == id);
    }

    [Fact]
    public void Sicherung_ist_vollstaendig()
    {
        var ziel = Path.Combine(Path.GetTempPath(), $"multinado-sich-{Guid.NewGuid():N}.db");
        try
        {
            _db.Sichern(ziel);
            var kopie = new Datenbank(ziel);
            Assert.Equal(0, MigrationRunner.Offen(kopie));
            Assert.Single(new KontenRepository(kopie).Alle());
            Assert.Throws<IOException>(() => _db.Sichern(ziel));
        }
        finally { SqliteConnection.ClearAllPools(); try { File.Delete(ziel); } catch { } }
    }

    [Fact]
    public void Datenbank_aus_0_10_2_wird_ohne_Verlust_umgestellt()
    {
        var pfad = Path.Combine(Path.GetTempPath(), $"multinado-alt-{Guid.NewGuid():N}.db");
        try
        {
            var alt = new Datenbank(pfad);
            var asm = typeof(MigrationRunner).Assembly;
            using (var c = alt.Oeffnen())
            {
                void Sql(string sql) { using var cmd = c.CreateCommand(); cmd.CommandText = sql; cmd.ExecuteNonQuery(); }
                Sql("CREATE TABLE _schema_migrationen (id INTEGER PRIMARY KEY AUTOINCREMENT, dateiname TEXT NOT NULL UNIQUE, angewendet_am TEXT NOT NULL DEFAULT (datetime('now')))");
                foreach (var res in asm.GetManifestResourceNames().Where(n => n.Contains(".Migrations.0") && n.EndsWith(".sql")).Order(StringComparer.Ordinal))
                {
                    var name = res[(res.IndexOf(".Migrations.", StringComparison.Ordinal) + 12)..];
                    if (string.CompareOrdinal(name, "007") >= 0) continue;
                    using var sr = new StreamReader(asm.GetManifestResourceStream(res)!);
                    Sql(sr.ReadToEnd());
                    Sql($"INSERT INTO _schema_migrationen (dateiname) VALUES ('{name}')");
                }
                Sql("UPDATE einstellung SET wert = '5' WHERE schluessel = 'fristen.newsletter_tage'");
                Sql("INSERT INTO regel (name, kategorie, frist_tage, reihenfolge) VALUES ('Mein Verein', 'Newsletter', 9, 500), ('Chef', 'Wichtig', NULL, 1), ('Alt normal', 'Normal', NULL, 600)");
                Sql("INSERT INTO regel_bedingung (regel_id, feld, vergleich, werte) SELECT id, 'AbsenderDomain', 'EndetMit', 'verein.de' FROM regel WHERE name = 'Mein Verein'");
            }
            Assert.Equal("007_einordnungen_und_mailbestand.sql", MigrationRunner.Anwenden(alt)[0]);
            var kat = new KategorienRepository(alt).Alle();
            Assert.Equal(5, kat.Single(k => k.Id == Kategorie.Newsletter.Id).FristTage);
            var regeln = new RegelnRepository(alt).Alle();
            var verein = regeln.Single(r => r.Name == "Mein Verein");
            Assert.Equal((Kategorie.Newsletter.Id, (int?)9), (verein.Kategorie.Id, verein.FristTage));
            Assert.Equal("verein.de", Assert.Single(verein.Bedingungen).Werte.Single());
            Assert.Equal(Kategorie.Wichtig.Id, regeln.Single(r => r.Name == "Chef").Kategorie.Id);
            Assert.Equal(Behandlung.Behalten, regeln.Single(r => r.Name == "Alt normal").Kategorie.Behandlung);
            Assert.Throws<KeyNotFoundException>(() => new EinstellungenRepository(alt).Ganzzahl("fristen.newsletter_tage"));
        }
        finally { SqliteConnection.ClearAllPools(); foreach (var f in new[] { pfad, pfad + "-wal", pfad + "-shm" }) try { File.Delete(f); } catch { } }
    }

    [Fact]
    public async Task Ausfuehren_ueberspringt_neu_nummerierte_Ordner_und_meldet_die_bearbeiteten_Ids()
    {
        var p = new TestPostfach();
        for (var i = 0; i < 5; i++) p.Ordnerliste["INBOX"].Ablegen(M($"w{i}@spam.de", "Werbung"));
        p.Ordnerliste["Spam"].Ablegen(M("x@spam.de", "Spam"));
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        var bestand = _mails.Alle(_konto);
        // Der Server hat den Posteingang neu nummeriert, ohne dass Multinado es schon weiß: dort nichts anfassen
        p.Ordnerliste["INBOX"].Validity = 7;
        var r = await Ausfuehrung.AusfuehrenAsync(p, _mails, _konto, Korb, bestand, [], [], default);
        var spam = bestand.Single(m => m.Ordner == "Spam");
        Assert.Equal([spam.Id], r.VerschobenIds);
        Assert.Equal(5, p.Ordnerliste["INBOX"].Mails.Count);
        Assert.Single(p.Ordnerliste[Korb].Mails);
    }

    [Fact]
    public async Task Ausfuehren_stoppt_sofort_wenn_es_nicht_mehr_erlaubt_ist_und_meldet_jedes_Paket()
    {
        var p = new TestPostfach();
        for (var i = 0; i < 450; i++) p.Ordnerliste["INBOX"].Ablegen(M($"w{i}@spam.de", "Werbung"));
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        var bestand = _mails.Alle(_konto);
        var pakete = new List<int>();
        var erlaubt = true;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Ausfuehrung.AusfuehrenAsync(p, _mails, _konto, Korb, bestand, [], [], default,
            darf: () => erlaubt, erledigt: (a, l) => { Assert.Equal(Aktion.InPapierkorb, a); pakete.Add(l.Count); erlaubt = false; }));
        Assert.Equal([Abgleich.Paket], pakete);
        Assert.Equal(450 - Abgleich.Paket, p.Ordnerliste["INBOX"].Mails.Count);
        Assert.Equal(450 - Abgleich.Paket, _mails.Alle(_konto).Count);
    }

    [Fact]
    public async Task Spamverdacht_wird_einmal_gekennzeichnet_und_nie_verschoben()
    {
        var p = new TestPostfach();
        p.Ordnerliste["Spam"].Ablegen(M("info@paypal.de", "Konto"));
        p.Ordnerliste["INBOX"].Ablegen(M("a@b.de", "Hallo"));
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        var spam = _mails.Alle(_konto).Where(m => m.Ordner == "Spam").ToList();
        var r = await Ausfuehrung.AusfuehrenAsync(p, _mails, _konto, Korb, [], [], [], default, markieren: spam);
        Assert.Single(r.MarkiertIds);
        Assert.Single(p.Markierungen);
        Assert.Single(p.Ordnerliste["Spam"].Mails);
        Assert.False(p.Ordnerliste.ContainsKey(Korb));
        // lokal vermerkt: beim nächsten Mal nicht erneut
        var nochmal = _mails.Alle(_konto).Where(m => m.Ordner == "Spam").ToList();
        Assert.True(Ausfuehrung.Markiert(nochmal[0]));
        r = await Ausfuehrung.AusfuehrenAsync(p, _mails, _konto, Korb, [], [], [], default, markieren: nochmal);
        Assert.Empty(r.MarkiertIds);
        Assert.Single(p.Markierungen);
    }

    [Fact]
    public async Task Nachtraeglich_gesetztes_behalten_schuetzt_auch_im_Papierkorb()
    {
        var p = new TestPostfach();
        p.Ordnerliste["INBOX"].Ablegen(M("werbung@spam.de", "Angebot"));
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        var regeln = new RegelnRepository(_db).Alle();
        var kat = new KategorienRepository(_db).Alle().ToDictionary(k => k.Id);
        // im anderen Mailprogramm nachträglich „behalten“ vergeben
        var uid = p.Ordnerliste["INBOX"].Mails.Keys.Single();
        p.Ordnerliste["INBOX"].Mails[uid] = p.Ordnerliste["INBOX"].Mails[uid] with { Kennzeichen = ["behalten"] };
        await Abgleich.AuffrischenAsync(p, _mails, _konto, Korb, default);
        var m = _mails.Alle(_konto).Single();
        Assert.Contains("behalten", m.Kopf.Kennzeichen!);
        Assert.Equal(Behandlung.Schuetzen, Bewertung.Entscheiden(m, regeln, kat, Jetzt, 30, false).Einordnung.Kategorie.Behandlung);
        // auch im Papierkorb: nie endgültig löschen
        var imKorb = m with { Papierkorb = true, PapierkorbSeit = Jetzt.AddDays(-400) };
        Assert.Equal(Aktion.ImPapierkorb, Bewertung.Entscheiden(imKorb, regeln, kat, Jetzt, 30, false).Aktion);
        // auch bei Frist 0 als geschützt erkennbar (wichtig für „Papierkorb leeren“)
        Assert.Equal(Behandlung.Schuetzen, Bewertung.Entscheiden(imKorb, regeln, kat, Jetzt, 0, false).Einordnung.Kategorie.Behandlung);
    }

    [Fact]
    public async Task Vom_Nutzer_zurueckgeholte_Mail_wird_nicht_erneut_aufgeraeumt()
    {
        var p = new TestPostfach();
        p.Ordnerliste["INBOX"].Ablegen(M("werbung@spam.de", "Angebot") with { MessageId = "<abc@spam.de>" });
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        var r = await Ausfuehrung.AusfuehrenAsync(p, _mails, _konto, Korb, _mails.Alle(_konto), [], [], default);
        Assert.Equal(1, r.Verschoben);
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        // Nutzer zieht die Mail in einem anderen Mailprogramm zurück in den Posteingang (neue UID)
        var korbUid = p.Ordnerliste[Korb].Mails.Keys.Single();
        await p.VerschiebenAsync(Korb, [korbUid], "INBOX", default);
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        var m = _mails.Alle(_konto).Single();
        Assert.False(m.Papierkorb);
        Assert.True(m.VomNutzerZurueck);
        var regeln = new RegelnRepository(_db).Alle();
        var kat = new KategorienRepository(_db).Alle().ToDictionary(k => k.Id);
        var unerwuenscht = new Regel(1, "weg", Feld.AbsenderDomain, Vergleich.EndetMit, ["spam.de"], Kategorie.Unerwuenscht);
        var e = Bewertung.Entscheiden(m, [unerwuenscht, .. regeln], kat, Jetzt, 30, false);
        Assert.Equal(Aktion.Behalten, e.Aktion);
        Assert.True(e.Einordnung.VomNutzerZurueck);
    }

    [Fact]
    public async Task Fehlende_MessageId_aus_altem_Bestand_wird_nachgetragen()
    {
        var p = new TestPostfach();
        var uid = p.Ordnerliste["INBOX"].Ablegen(M("werbung@spam.de", "Angebot"));   // eingelesen „ohne“ Message-ID, wie vor 0.15.0
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        Assert.Equal("", _mails.Alle(_konto).Single().Kopf.MessageId);
        p.Ordnerliste["INBOX"].Mails[uid] = p.Ordnerliste["INBOX"].Mails[uid] with { MessageId = "alt@spam.de" };
        await Abgleich.AuffrischenAsync(p, _mails, _konto, Korb, default);
        Assert.Equal("alt@spam.de", _mails.Alle(_konto).Single().Kopf.MessageId);
    }

    [Fact]
    public async Task Selbst_in_den_Papierkorb_gezogene_Mail_bleibt_nach_dem_Zurueckholen()
    {
        var p = new TestPostfach();
        p.Ordnerliste.TryAdd(Korb, new TestPostfach.Ordner(OrdnerArt.Papierkorb));
        p.Ordnerliste[Korb].Ablegen(M("werbung@spam.de", "Angebot") with { MessageId = "eigen@spam.de" });   // vom Nutzer selbst hineingezogen
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        await Abgleich.AuffrischenAsync(p, _mails, _konto, Korb, default);
        await p.VerschiebenAsync(Korb, [p.Ordnerliste[Korb].Mails.Keys.Single()], "INBOX", default);
        await Abgleich.AusfuehrenAsync(p, _mails, _konto, Korb, 1000, null, default);
        Assert.True(_mails.Alle(_konto).Single().VomNutzerZurueck);
    }
}
