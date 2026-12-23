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

/// <summary>Volltext einer Mail zur Ansicht: Kopf, reiner Text und (falls vorhanden) HTML.</summary>
public sealed record MailInhalt(string Von, string An, string Betreff, DateTimeOffset Datum, string Text, string? Html)
{
    /// <summary>Reine Absenderadresse (für Bild-Freigaben).</summary>
    public string Absender { get; init; } = "";
    public string AbsenderDomain => Absender.Contains('@') ? Absender[(Absender.LastIndexOf('@') + 1)..].ToLowerInvariant() : "";
}

/// <summary>
/// Verbindungstest und Einzelansicht (nur lesend, Mails bleiben ungelesen). Abgleich und Ausführen siehe <see cref="ImapVerbindung"/>.
/// </summary>
public static class ImapDienst
{
    public const int TextAuszugLaenge = 500;

    internal static async Task<ImapClient> VerbindenAsync(ImapZugang z, CancellationToken ct)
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

    /// <summary>Verständlicher Text zu einem Fehler beim Abruf.</summary>
    public static string Fehlertext(Exception ex) => ex switch
    {
        AuthenticationException => "Anmeldung abgelehnt. Bitte Benutzername und Passwort prüfen. Bei Gmail, GMX, Web.de und anderen Anbietern ist oft ein eigenes App-Passwort und das Einschalten von IMAP in den Einstellungen des Postfachs nötig.",
        System.Net.Sockets.SocketException or System.Net.Http.HttpRequestException => "Der Mailserver ist nicht erreichbar. Bitte Internetverbindung und Servernamen prüfen. (" + ex.Message + ")",
        TimeoutException => "Der Mailserver antwortet nicht rechtzeitig. Später erneut versuchen.",
        _ => ex.Message,
    };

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

    internal static async Task KoepfeLesenAsync(ImapClient client, IMailFolder ordner, bool istSpam, IList<UniqueId> uids, List<PostfachMail> liste, CancellationToken ct)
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
