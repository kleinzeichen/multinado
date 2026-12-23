using Microsoft.Data.Sqlite;
using Multinado.Data;
using Multinado.Domain;

namespace Multinado.Tests;

public sealed class DatenbankTests : IDisposable
{
    readonly string _pfad = Path.Combine(Path.GetTempPath(), $"multinado-test-{Guid.NewGuid():N}.db");
    readonly Datenbank _db;

    public DatenbankTests()
    {
        _db = new Datenbank(_pfad);
        _db.Initialisieren();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { File.Delete(_pfad); } catch { }
    }

    [Fact]
    public void Migrationen_sind_wiederholbar()
    {
        Assert.Empty(MigrationRunner.Anwenden(_db));
    }

    [Fact]
    public void Seed_Einstellungen_vorhanden_und_typgerecht()
    {
        var e = new EinstellungenRepository(_db);
        Assert.Equal(3, new KategorienRepository(_db).Alle().Single(k => k.Id == Kategorie.Newsletter.Id).FristTage);
        Assert.Equal(2000, e.Ganzzahl("abruf.anzahl_mails"));
        Assert.Equal(30, e.Ganzzahl("fristen.papierkorb_tage"));
        Assert.Equal("Jedes Mal fragen", e.Text("fehlerbericht.modus"));
        Assert.True(e.Wahrheit("protokoll.aktiv"));
        Assert.Equal("", e.Text("ki.api_schluessel"));
        foreach (var x in e.Alle())
        {
            Assert.False(string.IsNullOrWhiteSpace(x.Hilfe));
            Assert.Equal(x.Wert, EinstellungenRepository.Normalisieren(x, x.Wert));
        }
    }

    [Fact]
    public void Einstellung_ungueltig_wird_abgelehnt()
    {
        var e = new EinstellungenRepository(_db).Alle().First(x => x.Typ == "ganzzahl");
        Assert.Throws<ArgumentException>(() => EinstellungenRepository.Normalisieren(e, "-1"));
        Assert.Throws<ArgumentException>(() => EinstellungenRepository.Normalisieren(e, "abc"));
    }

    [Fact]
    public void Vorlagen_sind_ladbar_und_Rechnung_wird_wichtig()
    {
        var regeln = new RegelnRepository(_db).Alle();
        Assert.True(regeln.Count >= 6);
        var m = new MailKopf("a@b.de", "Mahnung zu Ihrer Bestellung", DateTimeOffset.Now, HatAbmeldeLink: true);
        Assert.Equal(Kategorie.Wichtig, Regelwerk.Einordnen(m, regeln).Kategorie);
    }

    [Fact]
    public void Regel_anlegen_aendern_loeschen()
    {
        var repo = new RegelnRepository(_db);
        var id = repo.Speichern(new Regel(0, "Test", Feld.Betreff, Vergleich.Enthaelt, ["xyz"], Kategorie.Unerwuenscht));
        repo.Speichern(new Regel(id, "Test2", Feld.Betreff, Vergleich.Enthaelt, ["abc"], Kategorie.Newsletter, 5));
        var r = repo.Alle().Single(x => x.Id == id);
        Assert.Equal("Test2", r.Name);
        Assert.Equal(5, r.FristTage);
        repo.Loeschen(id);
        Assert.DoesNotContain(repo.Alle(), x => x.Id == id);
        Assert.Throws<ArgumentException>(() => repo.Speichern(new Regel(0, "leer", Feld.Betreff, Vergleich.Enthaelt, [], Kategorie.Wichtig)));
    }

    [Fact]
    public void Regel_mit_mehreren_Bedingungen_speichern_und_loeschen()
    {
        var repo = new RegelnRepository(_db);
        var b = new List<Bedingung> { new(Feld.AbsenderDomain, Vergleich.EndetMit, ["kanzlei.de"]), new(Feld.AbmeldeLink, Vergleich.Enthaelt, []) };
        var id = repo.Speichern(new Regel(0, "Kanzlei-Rundschreiben", b, Kategorie.Newsletter, 7, 1));
        var r = repo.Alle().First();
        Assert.Equal(id, r.Id);
        Assert.Equal(2, r.Bedingungen.Count);
        Assert.Equal(Feld.AbmeldeLink, r.Bedingungen[1].Feld);
        repo.Speichern(r with { Bedingungen = [b[0]] });
        Assert.Single(repo.Alle().Single(x => x.Id == id).Bedingungen);
        Assert.Throws<ArgumentException>(() => repo.Speichern(r with { Bedingungen = [] }));
        repo.Loeschen(id);
        using var c = _db.Oeffnen();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM regel_bedingung WHERE regel_id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        Assert.Equal(0L, (long)cmd.ExecuteScalar()!);
    }

    [Fact]
    public void Vorlagen_stehen_nach_altem_Vorrang()
    {
        int Rang(Kategorie k) => k.Behandlung switch { Behandlung.Schuetzen => 0, Behandlung.Vorlegen => 1, Behandlung.Markieren => 2, Behandlung.Sofort => 3, Behandlung.NachFrist => 4, _ => 5 };
        var raenge = new RegelnRepository(_db).Alle().Select(r => Rang(r.Kategorie)).ToList();
        Assert.Equal(raenge.Order(), raenge);
    }

    [Fact]
    public void Korrektur_kommt_direkt_hinter_die_Schutzregeln()
    {
        var repo = new RegelnRepository(_db);
        for (var i = 0; i < 12; i++)
        {
            var id = repo.Speichern(new Regel(0, $"K{i}", Feld.Absender, Vergleich.Gleich, [$"x{i}@y.de"], Kategorie.Unerwuenscht, null, 999));
            repo.HinterSchutzregelnEinreihen(id);
        }
        var alle = repo.Alle();
        Assert.Equal(Kategorie.Geschuetzt, alle[0].Kategorie);
        Assert.Equal("K11", alle[1].Name);
        Assert.Equal(alle.Select(r => r.Reihenfolge), alle.Select((_, i) => (i + 1) * 10));
    }

    [Fact]
    public void Domain_Korrektur_laesst_Absender_Ausnahmen_derselben_Domain_vorgehen()
    {
        var repo = new RegelnRepository(_db);
        var ausnahme = repo.Speichern(new Regel(0, "Chef", Feld.Absender, Vergleich.Gleich, ["chef@firma.de"], Kategorie.Wichtig, null, 999));
        repo.HinterSchutzregelnEinreihen(ausnahme);
        var domain = repo.Speichern(new Regel(0, "Firma weg", Feld.AbsenderDomain, Vergleich.EndetMit, ["firma.de"], Kategorie.Unerwuenscht, null, 999));
        repo.HinterSchutzregelnEinreihen(domain);
        var andere = repo.Speichern(new Regel(0, "Shop weg", Feld.AbsenderDomain, Vergleich.EndetMit, ["shop.de"], Kategorie.Unerwuenscht, null, 999));
        repo.HinterSchutzregelnEinreihen(andere);
        var namen = repo.Alle().Select(r => r.Name).ToList();
        Assert.True(namen.IndexOf("Chef") < namen.IndexOf("Firma weg"));
        Assert.Equal(1, namen.IndexOf("Shop weg"));   // ohne Ausnahme: ganz nach oben hinter die Schutzregel
    }

    [Fact]
    public void Bildfreigabe_fuer_Absender_und_Domain()
    {
        var repo = new BildFreigabeRepository(_db);
        Assert.False(repo.Erlaubt("news@shop.de"));
        repo.Erlauben("Domain", "shop.de");
        Assert.True(repo.Erlaubt("News@mail.SHOP.de"));
        Assert.False(repo.Erlaubt("a@meinshop.de"));
        repo.Entziehen("news@mail.shop.de");
        Assert.False(repo.Erlaubt("news@shop.de"));
        repo.Erlauben("Absender", "a@b.de");
        Assert.True(repo.Erlaubt("A@B.de"));
        Assert.False(repo.Erlaubt("c@b.de"));
    }

    [Fact]
    public void Konto_anlegen_aendern_loeschen()
    {
        var repo = new KontenRepository(_db);
        var k = new Konto { Name = "Privat", Adresse = "a@b.de", ImapServer = "imap.b.de", Benutzer = "a@b.de", PasswortGeschuetzt = [1, 2, 3] };
        repo.Speichern(k);
        var gelesen = repo.Alle().Single();
        Assert.True(gelesen.Vorschau);
        Assert.Equal(new byte[] { 1, 2, 3 }, gelesen.PasswortGeschuetzt);
        gelesen.Name = "Neu";
        repo.Speichern(gelesen);
        Assert.Equal("Neu", repo.Alle().Single().Name);
        repo.Loeschen(gelesen.Id);
        Assert.Empty(repo.Alle());
    }

    [Fact]
    public void Protokoll_zeigt_letzten_Lauf_und_laedt_aeltere()
    {
        var p = new ProtokollRepository(_db);
        var m = new MailKopf("a@b.de", "x", DateTimeOffset.Now);
        var e = Regelwerk.Entscheiden(m, [], DateTimeOffset.Now, 3);
        var l1 = p.NeuerLauf();
        for (var i = 0; i < 3; i++) p.Schreiben(l1, null, m, e, true);
        var l2 = p.NeuerLauf();
        p.Schreiben(l2, null, m, e, true);
        p.Schreiben(l2, null, m, e, true);
        Assert.Equal(l2, p.LetzterLauf()!.Id);
        var letzter = p.EintraegeDesLaufs(l2);
        Assert.Equal(2, letzter.Count);
        var aeltere = p.Aeltere(letzter.Min(x => x.Id), 2);
        Assert.Equal(2, aeltere.Count);
        Assert.Single(p.Aeltere(aeltere.Min(x => x.Id)));
        p.Leeren();
        Assert.Null(p.LetzterLauf());
    }

    [Fact]
    public void Regeln_alle_an_und_aus()
    {
        var r = new RegelnRepository(_db);
        r.AlleAktivSetzen(false);
        Assert.All(r.Alle(), x => Assert.False(x.Aktiv));
        var id = r.Alle()[0].Id;
        r.AktivSetzen(id, true);
        Assert.Single(r.Alle(), x => x.Aktiv);
    }

    [Fact]
    public void Schreibsperre_verhindert_Aenderungen()
    {
        _db.Schreibsperre = true;
        Assert.ThrowsAny<SqliteException>(() => new EinstellungenRepository(_db).Schreiben("fristen.papierkorb_tage", "5"));
        _db.Schreibsperre = false;
    }
}
