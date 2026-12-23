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
    /// <summary>Die ganze Mail im Originalformat (zum Speichern als .eml).</summary>
    public byte[] Roh { get; init; } = [];
    /// <summary>Anhänge: Dateiname und Inhalt.</summary>
    public IReadOnlyList<(string Name, byte[] Inhalt)> Anhaenge { get; init; } = [];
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
                ImSpamOrdner: istSpam, Kennzeichen: kennzeichen, MessageId: (env?.MessageId ?? "").Trim().Trim('<', '>'));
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
        using var roh = new MemoryStream();
        await m.WriteToAsync(roh, ct);
        var anhaenge = new List<(string, byte[])>();
        foreach (var teil in m.BodyParts)
        {
            if (teil is MessagePart mp && mp.Message is not null)   // weitergeleitete Mail
            {
                using var ms = new MemoryStream();
                await mp.Message.WriteToAsync(ms, ct);
                var mname = mp.ContentDisposition?.FileName ?? DateinameAusText(mp.Message.Subject ?? "", "Weitergeleitete Mail");
                if (!mname.EndsWith(".eml", StringComparison.OrdinalIgnoreCase)) mname += ".eml";
                anhaenge.Add((mname, ms.ToArray()));
            }
            else if (teil is MimePart p && !(p is TextPart && string.IsNullOrEmpty(p.FileName)))
            {
                var name = p.FileName ?? p.ContentType.Name;
                // eingebettete Bilder (cid) ohne Dateiname gehören zur Darstellung, nicht zu den Anhängen
                if (string.IsNullOrEmpty(name) && !p.IsAttachment) continue;
                using var ms = new MemoryStream();
                p.Content?.DecodeTo(ms);
                anhaenge.Add((name ?? $"anhang{anhaenge.Count + 1}", ms.ToArray()));
            }
        }
        return new MailInhalt(m.From.ToString(), m.To.ToString(), m.Subject ?? "", m.Date, text, m.HtmlBody is { } html ? EingebetteteBilder(m, html) : null)
            { Absender = absender, Roh = roh.ToArray(), Anhaenge = anhaenge };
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

    /// <summary>Dateiname aus einem Betreff: „/“ und „\“ sind dort Text (z. B. „Rechnung 10/2026“), kein Pfad.</summary>
    public static string DateinameAusText(string text, string ersatz) => Dateiname(text.Replace('/', '-').Replace('\\', '-'), ersatz);

    /// <summary>Macht aus einem Betreff oder Anhangnamen einen sicheren Dateinamen (keine Pfade, keine verbotenen Zeichen, nicht zu lang).</summary>
    public static string Dateiname(string name, string ersatz)
    {
        var n = Path.GetFileName(name.Replace('\\', '/').Split('/').Last());
        foreach (var c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
        n = n.Trim().TrimEnd('.');
        if (n.Length == 0) n = ersatz;
        var stamm = Path.GetFileNameWithoutExtension(n).ToUpperInvariant();
        if (stamm is "CON" or "PRN" or "AUX" or "NUL" || (stamm.Length == 4 && (stamm.StartsWith("COM") || stamm.StartsWith("LPT")) && char.IsDigit(stamm[3]))) n = "_" + n;
        if (n.Length > 120)
        {
            var endung = Path.GetExtension(n);
            if (endung.Length > 12) endung = "";   // „Rechnung Nr. 4711. Ihre Bestellung …“: kein echter Dateityp
            n = n[..(120 - endung.Length)].TrimEnd('.', ' ') + endung;
        }
        return n;
    }

    /// <summary>Sehr einfache HTML-zu-Text-Wandlung für die Textansicht (keine Skripte, keine Bilder, keine Nachladungen).</summary>
    public static string HtmlZuText(string html)
    {
        // Zeitgrenze: eine riesige, absichtlich kaputte HTML-Mail darf die Ansicht nicht einfrieren
        var zeit = TimeSpan.FromSeconds(2);
        const System.Text.RegularExpressions.RegexOptions ic = System.Text.RegularExpressions.RegexOptions.IgnoreCase;
        try
        {
            var s = System.Text.RegularExpressions.Regex.Replace(html, @"<(script|style|head)[^>]*>.*?</\1>", "", System.Text.RegularExpressions.RegexOptions.Singleline | ic, zeit);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"<\s*(br|/p|/div|/tr|/h\d|/li)\s*/?>", "\n", ic, zeit);
            s = System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", "", ic, zeit);
            s = System.Net.WebUtility.HtmlDecode(s);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"[ \t]+\n", "\n", ic, zeit);
            return System.Text.RegularExpressions.Regex.Replace(s, @"\n{3,}", "\n\n", ic, zeit).Trim();
        }
        catch (System.Text.RegularExpressions.RegexMatchTimeoutException)
        {
            return "(Der Text dieser Mail ist zu umfangreich oder fehlerhaft aufgebaut, um ihn als reinen Text darzustellen.)";
        }
    }
}
