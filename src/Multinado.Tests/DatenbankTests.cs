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
        Assert.Equal(3, e.Ganzzahl("fristen.newsletter_tage"));
        Assert.Equal(30, e.Ganzzahl("fristen.papierkorb_tage"));
        Assert.False(e.Wahrheit("fehlerbericht.aktiv"));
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
    public void Schreibsperre_verhindert_Aenderungen()
    {
        _db.Schreibsperre = true;
        Assert.ThrowsAny<SqliteException>(() => new EinstellungenRepository(_db).Schreiben("fristen.newsletter_tage", "5"));
        _db.Schreibsperre = false;
    }
}
