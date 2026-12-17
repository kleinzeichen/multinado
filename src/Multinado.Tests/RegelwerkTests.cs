using Multinado.Domain;

namespace Multinado.Tests;

public class RegelwerkTests
{
    static readonly DateTimeOffset Jetzt = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    static Regel R(Feld f, Vergleich v, Kategorie k, int? frist = null, int reihe = 100, params string[] werte)
        => new(reihe, $"{k}-{f}", f, v, werte, k, frist, reihe);

    static readonly Regel[] Vorlagen =
    [
        R(Feld.Kennzeichen, Vergleich.Gleich, Kategorie.Geschuetzt, null, 10, "behalten"),
        R(Feld.Betreff, Vergleich.Enthaelt, Kategorie.Wichtig, null, 20, "Rechnung", "Mahnung"),
        R(Feld.SpamOrdner, Vergleich.EndetMit, Kategorie.SpamVerdacht, null, 50, "paypal.de"),
        R(Feld.AbmeldeLink, Vergleich.Enthaelt, Kategorie.Newsletter, null, 60),
        R(Feld.AbsenderDomain, Vergleich.EndetMit, Kategorie.Unerwuenscht, null, 80, "werbung.example"),
    ];

    [Fact]
    public void Rechnung_mit_Abmeldelink_wird_vorgelegt_nicht_weggeraeumt()
    {
        var m = new MailKopf("shop@laden.de", "Ihre Rechnung 4711", Jetzt.AddDays(-10), HatAbmeldeLink: true);
        var e = Regelwerk.Entscheiden(m, Vorlagen, Jetzt, 3);
        Assert.Equal(Aktion.Vorlegen, e.Aktion);
    }

    [Fact]
    public void Kennzeichen_behalten_schuetzt_vor_allem()
    {
        var m = new MailKopf("x@werbung.example", "Rechnung", Jetzt.AddDays(-99), HatAbmeldeLink: true, Kennzeichen: ["Behalten"]);
        Assert.Equal(Kategorie.Geschuetzt, Regelwerk.Einordnen(m, Vorlagen).Kategorie);
        Assert.Equal(Aktion.Behalten, Regelwerk.Entscheiden(m, Vorlagen, Jetzt, 3).Aktion);
    }

    [Fact]
    public void Newsletter_wartet_bis_Frist_abgelaufen()
    {
        var neu = new MailKopf("news@a.de", "Angebote", Jetzt.AddDays(-2), HatAbmeldeLink: true);
        var alt = new MailKopf("news@a.de", "Angebote", Jetzt.AddDays(-3), HatAbmeldeLink: true);
        Assert.Equal(Aktion.Abwarten, Regelwerk.Entscheiden(neu, Vorlagen, Jetzt, 3).Aktion);
        Assert.Equal(Aktion.InPapierkorb, Regelwerk.Entscheiden(alt, Vorlagen, Jetzt, 3).Aktion);
    }

    [Fact]
    public void Eigene_Frist_der_Regel_geht_vor()
    {
        var regeln = new[] { R(Feld.AbmeldeLink, Vergleich.Enthaelt, Kategorie.Newsletter, 7) };
        var m = new MailKopf("news@a.de", "x", Jetzt.AddDays(-5), HatAbmeldeLink: true);
        var e = Regelwerk.Entscheiden(m, regeln, Jetzt, 3);
        Assert.Equal(Aktion.Abwarten, e.Aktion);
        Assert.Equal(Jetzt.AddDays(2), e.FaelligAm);
    }

    [Fact]
    public void Unerwuenscht_sofort_in_Papierkorb()
    {
        var m = new MailKopf("Werbung <info@mail.werbung.example>", "Hallo", Jetzt);
        Assert.Equal(Aktion.InPapierkorb, Regelwerk.Entscheiden(m, Vorlagen, Jetzt, 3).Aktion);
    }

    [Fact]
    public void Domain_endet_mit_trifft_keine_fremde_Domain()
    {
        var r = R(Feld.AbsenderDomain, Vergleich.EndetMit, Kategorie.Unerwuenscht, null, 1, "bank.de");
        Assert.True(Regelwerk.Passt(r, new MailKopf("a@bank.de", "", Jetzt)));
        Assert.True(Regelwerk.Passt(r, new MailKopf("a@post.bank.de", "", Jetzt)));
        Assert.False(Regelwerk.Passt(r, new MailKopf("a@meinebank.de", "", Jetzt)));
    }

    [Fact]
    public void Spam_von_bekannter_Domain_wird_nur_markiert()
    {
        var m = new MailKopf("service@paypal.de", "Konto", Jetzt, ImSpamOrdner: true);
        Assert.Equal(Aktion.Markieren, Regelwerk.Entscheiden(m, Vorlagen, Jetzt, 3).Aktion);
        var nichtSpam = m with { ImSpamOrdner = false };
        Assert.Equal(Aktion.Behalten, Regelwerk.Entscheiden(nichtSpam, Vorlagen, Jetzt, 3).Aktion);
    }

    [Fact]
    public void Betreff_endet_mit_ohne_Domaingrenze()
    {
        var r = R(Feld.Betreff, Vergleich.EndetMit, Kategorie.Wichtig, null, 1, "Rechnung");
        Assert.True(Regelwerk.Passt(r, new MailKopf("a@b.de", "Ihre Rechnung", Jetzt)));
    }

    [Fact]
    public void Inaktive_Regel_greift_nicht()
    {
        var r = R(Feld.Betreff, Vergleich.Enthaelt, Kategorie.Unerwuenscht, null, 1, "x") with { Aktiv = false };
        Assert.Equal(Kategorie.Normal, Regelwerk.Einordnen(new MailKopf("a@b.de", "x", Jetzt), [r]).Kategorie);
    }

    [Fact]
    public void Leerer_Suchbegriff_trifft_nie()
    {
        var r = R(Feld.Betreff, Vergleich.Enthaelt, Kategorie.Unerwuenscht, null, 1, " ");
        Assert.False(Regelwerk.Passt(r, new MailKopf("a@b.de", "irgendwas", Jetzt)));
    }

    [Fact]
    public void Papierkorb_Frist()
    {
        Assert.False(Regelwerk.EndgueltigLoeschen(Jetzt.AddDays(-29), 30, Jetzt));
        Assert.True(Regelwerk.EndgueltigLoeschen(Jetzt.AddDays(-30), 30, Jetzt));
        Assert.False(Regelwerk.EndgueltigLoeschen(Jetzt.AddDays(-999), 0, Jetzt));
    }

    [Fact]
    public void Klartext_ist_vollstaendig_und_eindeutig()
    {
        Assert.Equal(Enum.GetValues<Kategorie>().Length, Klartext.Kategorien.Count);
        Assert.Equal(Enum.GetValues<Feld>().Length, Klartext.Felder.Count);
        Assert.Equal(Enum.GetValues<Vergleich>().Length, Klartext.Vergleiche.Count);
        Assert.Equal(Klartext.Kategorien.Count, Klartext.Kategorien.Values.Distinct().Count());
    }
}
