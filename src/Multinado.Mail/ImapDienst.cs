using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using MimeKit;
using Multinado.Domain;

namespace Multinado.Mail;

/// <summary>Zugangsdaten für einen IMAP-Abruf. Das Passwort liegt nur im Speicher.</summary>
public sealed record ImapZugang(string Server, int Port, bool Ssl, string Benutzer, string Passwort)
{
    public override string ToString() => $"{Benutzer}@{Server}:{Port}";
}

/// <summary>Eine Mail aus dem Postfach samt Ordnername, nur Kopfdaten und kurzer Textauszug.</summary>
public sealed record PostfachMail(string Ordner, uint Uid, MailKopf Kopf);

/// <summary>
/// Merkt sich je Ordner, bis zu welcher UID schon gelesen wurde, damit „Weitere Mails laden“ genau dort weitermacht.
/// </summary>
public sealed class AbrufStand
{
    /// <summary>Ordnername → kleinste bereits gelesene UID (exklusive Obergrenze für den nächsten Abruf).</summary>
    public Dictionary<string, uint> Grenze { get; } = [];
    /// <summary>Wie viele ältere Mails nach dem letzten Abruf noch ungelesen in den Ordnern liegen.</summary>
    public int Rest { get; set; } = -1;
}

/// <summary>Volltext einer Mail zur Ansicht: Kopf, reiner Text und (falls vorhanden) HTML.</summary>
public sealed record MailInhalt(string Von, string An, string Betreff, DateTimeOffset Datum, string Text, string? Html)
{
    /// <summary>Reine Absenderadresse (für Bild-Freigaben).</summary>
    public string Absender { get; init; } = "";
    public string AbsenderDomain => Absender.Contains('@') ? Absender[(Absender.LastIndexOf('@') + 1)..].ToLowerInvariant() : "";
}

/// <summary>
/// Lesender IMAP-Zugriff. In Version 0.10.0 wird auf dem Server nichts verändert:
/// keine Verschiebung, kein Löschen, keine Markierung (auch nicht „gelesen“).
/// </summary>
public static class ImapDienst
{
    public const int TextAuszugLaenge = 500;

    static async Task<ImapClient> VerbindenAsync(ImapZugang z, CancellationToken ct)
    {
        var client = new ImapClient { Timeout = 30000 };
        try
        {
            // Nie unverschlüsselt anmelden: Port 143 nur mit Pflicht-STARTTLS, sonst SSL/TLS ab Verbindungsbeginn.
            if (!z.Ssl) throw new InvalidOperationException("Unverschlüsselte Verbindungen sind nicht erlaubt, weil das Passwort sonst mitgelesen werden könnte.");
            var sicherheit = z.Port == 143 ? SecureSocketOptions.StartTls : SecureSocketOptions.SslOnConnect;
            await client.ConnectAsync(z.Server.Trim(), z.Port, sicherheit, ct);
            await client.AuthenticateAsync(z.Benutzer.Trim(), z.Passwort, ct);
            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    /// <summary>Prüft Verbindung und Anmeldung. Gibt eine verständliche Meldung zurück.</summary>
    public static async Task<(bool Ok, string Meldung)> TestenAsync(ImapZugang z, CancellationToken ct = default)
    {
        try
        {
            using var client = await VerbindenAsync(z, ct);
            var inbox = client.Inbox;
            await inbox.OpenAsync(FolderAccess.ReadOnly, ct);
            var n = inbox.Count;
            await client.DisconnectAsync(true, ct);
            return (true, $"Verbindung erfolgreich. Im Posteingang liegen {n} Mails.");
        }
        catch (AuthenticationException)
        {
            return (false, "Anmeldung abgelehnt. Bitte Benutzername und Passwort prüfen. Bei Gmail, GMX, Web.de und anderen Anbietern ist oft ein eigenes App-Passwort und das Einschalten von IMAP in den Einstellungen des Postfachs nötig.");
        }
        catch (Exception ex)
        {
            return (false, "Verbindung fehlgeschlagen: " + ex.Message);
        }
    }

    /// <summary>
    /// Liest die nächsten <paramref name="anzahl"/> Mails (neueste zuerst) aus Posteingang und Spam-Ordner zusammen.
    /// Die Grenze gilt für beide Ordner gemeinsam; <paramref name="stand"/> merkt sich die Position für weitere Abrufe.
    /// Auf dem Server wird nichts verändert (nur lesend geöffnet, Inhalte nicht als gelesen markiert).
    /// </summary>
    public static async Task<List<PostfachMail>> LesenAsync(ImapZugang z, int anzahl, AbrufStand stand, CancellationToken ct = default)
    {
        using var client = await VerbindenAsync(z, ct);
        var ordner = new List<(IMailFolder Ordner, bool Spam)> { (client.Inbox, false) };
        if ((client.Capabilities & (ImapCapabilities.SpecialUse | ImapCapabilities.XList)) != 0)
        {
            try { if (client.GetFolder(SpecialFolder.Junk) is { } spam) ordner.Add((spam, true)); } catch { }
        }
        var jeOrdner = new List<List<PostfachMail>>();
        var offen = new Dictionary<string, List<UniqueId>>();
        foreach (var (f, istSpam) in ordner)
        {
            await f.OpenAsync(FolderAccess.ReadOnly, ct);
            var uids = f.Count == 0 ? [] : (await f.SearchAsync(SearchQuery.All, ct)).OrderBy(u => u.Id).ToList();
            if (stand.Grenze.TryGetValue(f.FullName, out var grenze)) uids = uids.Where(u => u.Id < grenze).ToList();
            offen[f.FullName] = uids;
            var auswahl = uids.Skip(Math.Max(0, uids.Count - anzahl)).ToList();
            var koepfe = new List<PostfachMail>();
            if (auswahl.Count > 0) await KoepfeLesenAsync(client, f, istSpam, auswahl, koepfe, ct);
            jeOrdner.Add(koepfe);
            await f.CloseAsync(false, ct);
        }
        var ergebnis = Zusammenfuehren(jeOrdner, anzahl);
        foreach (var g in ergebnis.GroupBy(m => m.Ordner))
            stand.Grenze[g.Key] = g.Min(m => m.Uid);
        // Ordner, aus denen nichts übernommen wurde, behalten ihre Grenze; Rest = alles unterhalb der jeweiligen Grenze
        stand.Rest = offen.Sum(o => stand.Grenze.TryGetValue(o.Key, out var gr) ? o.Value.Count(u => u.Id < gr) : o.Value.Count);
        await client.DisconnectAsync(true, ct);
        return ergebnis;
    }

    /// <summary>
    /// Führt die Kandidaten mehrerer Ordner zu höchstens <paramref name="anzahl"/> Mails zusammen. Je Ordner wird lückenlos
    /// von der höchsten UID abwärts übernommen (jeweils die neuere der nächsten Mails je Ordner), damit beim Nachladen
    /// unterhalb der kleinsten übernommenen UID keine Mail übersprungen wird, auch bei falschem Datum.
    /// </summary>
    public static List<PostfachMail> Zusammenfuehren(IEnumerable<IReadOnlyList<PostfachMail>> jeOrdner, int anzahl)
    {
        var listen = jeOrdner.Select(l => l.OrderByDescending(m => m.Uid).ToList()).Where(l => l.Count > 0).ToList();
        var pos = new int[listen.Count];
        var ergebnis = new List<PostfachMail>();
        while (ergebnis.Count < anzahl)
        {
            var beste = -1;
            for (var i = 0; i < listen.Count; i++)
                if (pos[i] < listen[i].Count && (beste < 0 || listen[i][pos[i]].Kopf.Datum > listen[beste][pos[beste]].Kopf.Datum)) beste = i;
            if (beste < 0) break;
            ergebnis.Add(listen[beste][pos[beste]++]);
        }
        return ergebnis.OrderByDescending(m => m.Kopf.Datum).ToList();
    }

    static async Task KoepfeLesenAsync(ImapClient client, IMailFolder ordner, bool istSpam, IList<UniqueId> uids, List<PostfachMail> liste, CancellationToken ct)
    {
        var items = MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope | MessageSummaryItems.Flags | MessageSummaryItems.PreviewText | MessageSummaryItems.InternalDate;
        if ((client.Capabilities & ImapCapabilities.GMailExt1) != 0) items |= MessageSummaryItems.GMailLabels;
        var anfrage = new FetchRequest(items) { Headers = new HeaderSet([HeaderId.ListUnsubscribe]) };
        foreach (var s in await ordner.FetchAsync(uids, anfrage, ct))
        {
            var env = s.Envelope;
            var absender = env?.From.Mailboxes.FirstOrDefault()?.Address ?? "";
            var kennzeichen = new List<string>();
            if (s.Keywords is not null) kennzeichen.AddRange(s.Keywords);
            if (s.GMailLabels is not null) kennzeichen.AddRange(s.GMailLabels);
            var text = s.PreviewText ?? "";
            if (text.Length > TextAuszugLaenge) text = text[..TextAuszugLaenge];
            var kopf = new MailKopf(
                absender, env?.Subject ?? "", env?.Date ?? s.InternalDate ?? DateTimeOffset.Now, text,
                HatAbmeldeLink: s.Headers?.Contains(HeaderId.ListUnsubscribe) == true,
                ImSpamOrdner: istSpam, Kennzeichen: kennzeichen);
            liste.Add(new PostfachMail(ordner.FullName, s.UniqueId.Id, kopf));
        }
    }

    /// <summary>Lädt eine einzelne Mail zur Ansicht. Ordner nur lesend geöffnet; MailKit liest mit BODY.PEEK, die Mail bleibt ungelesen.</summary>
    public static async Task<MailInhalt> InhaltLesenAsync(ImapZugang z, string ordnerName, uint uid, CancellationToken ct = default)
    {
        using var client = await VerbindenAsync(z, ct);
        var f = await client.GetFolderAsync(ordnerName, ct);
        await f.OpenAsync(FolderAccess.ReadOnly, ct);
        var m = await f.GetMessageAsync(new UniqueId(uid), ct);
        await f.CloseAsync(false, ct);
        await client.DisconnectAsync(true, ct);
        var text = m.TextBody ?? (m.HtmlBody is { } h ? HtmlZuText(h) : "");
        var absender = m.From.Mailboxes.FirstOrDefault()?.Address ?? "";
        return new MailInhalt(m.From.ToString(), m.To.ToString(), m.Subject ?? "", m.Date, text, m.HtmlBody is { } html ? EingebetteteBilder(m, html) : null) { Absender = absender };
    }

    /// <summary>Ersetzt cid:-Verweise auf eingebettete Bilder durch data:-URIs (bis 5 MB je Bild), damit die Ansicht nichts nachladen muss.</summary>
    static string EingebetteteBilder(MimeMessage m, string html)
    {
        foreach (var teil in m.BodyParts.OfType<MimePart>().Where(t => !string.IsNullOrEmpty(t.ContentId) && t.ContentType.MediaType == "image"))
        {
            using var ms = new MemoryStream();
            teil.Content?.DecodeTo(ms);
            if (ms.Length == 0 || ms.Length > 5_000_000) continue;
            var daten = $"data:{teil.ContentType.MimeType};base64,{Convert.ToBase64String(ms.ToArray())}";
            html = System.Text.RegularExpressions.Regex.Replace(html, "cid:" + System.Text.RegularExpressions.Regex.Escape(teil.ContentId!.Trim('<', '>')) + "(?=[\"'\\s)>]|$)", _ => daten, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
        return html;
    }

    /// <summary>Sehr einfache HTML-zu-Text-Wandlung für die Textansicht (keine Skripte, keine Bilder, keine Nachladungen).</summary>
    public static string HtmlZuText(string html)
    {
        var s = System.Text.RegularExpressions.Regex.Replace(html, @"<(script|style|head)[^>]*>.*?</\1>", "", System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        s = System.Text.RegularExpressions.Regex.Replace(s, @"<\s*(br|/p|/div|/tr|/h\d|/li)\s*/?>", "\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        s = System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", "");
        s = System.Net.WebUtility.HtmlDecode(s);
        s = System.Text.RegularExpressions.Regex.Replace(s, @"[ \t]+\n", "\n");
        return System.Text.RegularExpressions.Regex.Replace(s, @"\n{3,}", "\n\n").Trim();
    }
}
