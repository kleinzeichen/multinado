using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Multinado.Domain;
using Multinado.Mail;

namespace Multinado.Tests;

/// <summary>Antwortet wie ein KI-Anbieter, ohne Netz; merkt sich die Anfragen.</summary>
sealed class FakeKi(Func<HttpRequestMessage, string, (HttpStatusCode, string)> antwort) : HttpMessageHandler
{
    public readonly List<(HttpRequestMessage Anfrage, string Inhalt)> Anfragen = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var inhalt = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
        Anfragen.Add((request, inhalt));
        var (code, text) = antwort(request, inhalt);
        return new HttpResponseMessage(code) { Content = new StringContent(text, Encoding.UTF8, "application/json") };
    }
}

public sealed class KiTests
{
    static readonly List<Kategorie> Kat = [Kategorie.Wichtig, Kategorie.Unerwuenscht, Kategorie.Newsletter];
    static readonly List<KiMail> Mails = [new(10, "a@kanzlei.de", "Rundschreiben", "Liebe Mandanten"), new(11, "b@x.de", "Ihre Rechnung", "Betrag")];
    const string Ergebnis = """{"ergebnisse":[{"nr":1,"fach":5},{"nr":2,"fach":2}]}""";

    [Fact]
    public void Antwort_wird_robust_ausgewertet()
    {
        Assert.Equal(new Dictionary<long, long?> { [10] = 5, [11] = 2 }, KiDienst.Auswerten("```json\n" + Ergebnis + "\n```", Mails, Kat));
        // unbekanntes Fach, falsche Nummer, Text statt Zahl
        var e = KiDienst.Auswerten("""{"ergebnisse":[{"nr":1,"fach":99},{"nr":7,"fach":2},{"nr":"2","fach":"4"}]}""", Mails, Kat);
        Assert.Equal(new Dictionary<long, long?> { [10] = null, [11] = 4 }, e);
        Assert.Throws<KiFehler>(() => KiDienst.Auswerten("Ich kann das nicht.", Mails, Kat));
        Assert.Throws<KiFehler>(() => KiDienst.Auswerten("{\"falsch\":1}", Mails, Kat));
    }

    [Fact]
    public void Anfrage_enthaelt_nur_Absender_Betreff_und_kurzen_Auszug()
    {
        var lang = new KiMail(1, "x@y.de", "Betreff", new string('a', 2000) + "GEHEIM");
        var text = KiDienst.MailText([lang]);
        Assert.DoesNotContain("GEHEIM", text);
        Assert.True(text.Length < KiDienst.AuszugLaenge + 100);
        var sys = KiDienst.SystemText(Kat);
        Assert.Contains("2: Wichtig", sys);
        Assert.Contains("5: Newsletter", sys);
    }

    [Theory]
    [InlineData(KiAnbieter.Claude, "https://api.anthropic.com/v1/messages")]
    [InlineData(KiAnbieter.ChatGpt, "https://api.openai.com/v1/chat/completions")]
    [InlineData(KiAnbieter.Gemini, "https://generativelanguage.googleapis.com/v1beta/models/m1:generateContent")]
    [InlineData(KiAnbieter.Ollama, "http://localhost:11434/api/chat")]
    public async Task Jeder_Anbieter_wird_richtig_angesprochen(KiAnbieter anbieter, string url)
    {
        var fake = new FakeKi((r, _) => (HttpStatusCode.OK, anbieter switch
        {
            KiAnbieter.Claude => new JsonObject { ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = Ergebnis }) }.ToJsonString(),
            KiAnbieter.ChatGpt => new JsonObject { ["choices"] = new JsonArray(new JsonObject { ["message"] = new JsonObject { ["content"] = Ergebnis } }) }.ToJsonString(),
            KiAnbieter.Gemini => new JsonObject { ["candidates"] = new JsonArray(new JsonObject { ["content"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = Ergebnis }) } }) }.ToJsonString(),
            _ => new JsonObject { ["message"] = new JsonObject { ["content"] = Ergebnis } }.ToJsonString(),
        }));
        var dienst = new KiDienst(new KiZugang(anbieter, "SCHLUESSEL", "m1", ""), new HttpClient(fake));
        var e = await dienst.EinordnenAsync(Mails, Kat, default);
        Assert.Equal(5, e[10]);
        var (anfrage, inhalt) = Assert.Single(fake.Anfragen);
        Assert.Equal(url, anfrage.RequestUri!.ToString());
        Assert.Contains("Rundschreiben", inhalt);
        var kopf = anfrage.Headers.ToString();
        if (anbieter == KiAnbieter.Ollama) Assert.DoesNotContain("SCHLUESSEL", kopf);
        else Assert.Contains("SCHLUESSEL", kopf);
        Assert.DoesNotContain("SCHLUESSEL", inhalt);   // nie im Inhalt oder in der Adresse
        Assert.DoesNotContain("SCHLUESSEL", anfrage.RequestUri.ToString());
    }

    [Fact]
    public async Task Fehler_werden_verstaendlich_gemeldet()
    {
        var dienst = new KiDienst(new KiZugang(KiAnbieter.Claude, "x", "", ""), new HttpClient(new FakeKi((_, _) => (HttpStatusCode.Unauthorized, "{\"error\":{\"message\":\"bad key\"}}"))));
        var ex = await Assert.ThrowsAsync<KiFehler>(() => dienst.EinordnenAsync(Mails, Kat, default));
        Assert.Contains("API-Schlüssel", ex.Message);
        var ohne = new KiDienst(new KiZugang(KiAnbieter.ChatGpt, "", "", ""), new HttpClient(new FakeKi((_, _) => (HttpStatusCode.OK, "{}"))));
        Assert.Contains("kein API-Schlüssel", (await Assert.ThrowsAsync<KiFehler>(() => ohne.TestenAsync(default))).Message);
        // unerwartete Antwortform und kaputte Adresse werden zu KiFehler, nie zu einem Absturz
        var komisch = new KiDienst(new KiZugang(KiAnbieter.ChatGpt, "k", "m", ""), new HttpClient(new FakeKi((_, _) => (HttpStatusCode.OK, "{\"choices\":[{\"message\":{\"content\":5}}]}"))));
        Assert.True((await Assert.ThrowsAsync<KiFehler>(() => komisch.EinordnenAsync(Mails, Kat, default))).NurDieseAnfrage);
        var adresse = new KiDienst(new KiZugang(KiAnbieter.Ollama, "", "m", "http://ungültig adresse"), new HttpClient(new FakeKi((_, _) => (HttpStatusCode.OK, "{}"))));
        await Assert.ThrowsAsync<KiFehler>(() => adresse.EinordnenAsync(Mails, Kat, default));
        var filter = new KiDienst(new KiZugang(KiAnbieter.Claude, "k", "m", ""), new HttpClient(new FakeKi((_, _) => (HttpStatusCode.BadRequest, "{}"))));
        Assert.True((await Assert.ThrowsAsync<KiFehler>(() => filter.EinordnenAsync(Mails, Kat, default))).NurDieseAnfrage);
    }

    [Fact]
    public async Task Ohne_Modell_wird_ein_guenstiges_aus_der_Liste_gewaehlt()
    {
        Assert.Equal("gpt-5-mini", KiDienst.GuenstigstesModell(["gpt-5.6-sol", "gpt-4.1-nano", "gpt-5-mini", "gpt-5-mini-2025-08-07", "gpt-realtime-mini", "dall-e-3"], KiAnbieter.ChatGpt));
        Assert.Equal("gemini-3.8-flash", KiDienst.GuenstigstesModell(["gemini-3.6-flash", "gemini-3.8-flash", "gemini-3.8-pro", "gemini-3.8-flash-image", "gemini-3.8-flash-lite", "gemini-flash-latest"], KiAnbieter.Gemini));
        Assert.Null(KiDienst.GuenstigstesModell(["text-embedding-3"], KiAnbieter.ChatGpt));
        Assert.Equal("gpt-5-mini", KiDienst.GuenstigstesModell(["gpt-4o-mini", "gpt-5-mini", "gpt-4.1-mini"], KiAnbieter.ChatGpt));
        Assert.True(KiDienst.IstLokal("localhost:11434"));
        Assert.True(KiDienst.IstLokal("http://127.0.0.1:11434/"));
        Assert.False(KiDienst.IstLokal("192.168.1.5:11434"));
        Assert.Equal("http://192.168.1.5:11434", KiDienst.OllamaBasis("192.168.1.5:11434/"));
        var fake = new FakeKi((r, _) => r.Method == HttpMethod.Get
            ? (HttpStatusCode.OK, """{"models":[{"name":"models/gemini-3.8-flash","supportedGenerationMethods":["generateContent"]},{"name":"models/embedding-1","supportedGenerationMethods":["embedContent"]}]}""")
            : (HttpStatusCode.OK, """{"candidates":[{"content":{"parts":[{"text":"{\"ok\":true}"}]}}]}"""));
        Assert.Equal("gemini-3.8-flash", await new KiDienst(new KiZugang(KiAnbieter.Gemini, "k", "", ""), new HttpClient(fake)).TestenAsync(default));
        Assert.Equal(2, fake.Anfragen.Count);
    }
}
