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
public sealed record PostfachMail(string Ordner, MailKopf Kopf);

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

    /// <summary>Liest die neuesten Mails aus Posteingang und (falls vorhanden) Spam-Ordner, ohne etwas zu verändern.</summary>
    public static async Task<List<PostfachMail>> NeuesteLesenAsync(ImapZugang z, int anzahl, CancellationToken ct = default)
    {
        using var client = await VerbindenAsync(z, ct);
        var liste = new List<PostfachMail>();
        await OrdnerLesenAsync(client, client.Inbox, false, anzahl, liste, ct);
        IMailFolder? spam = null;
        if ((client.Capabilities & (ImapCapabilities.SpecialUse | ImapCapabilities.XList)) != 0)
        {
            try { spam = client.GetFolder(SpecialFolder.Junk); } catch { spam = null; }
        }
        if (spam is not null) await OrdnerLesenAsync(client, spam, true, anzahl, liste, ct);
        await client.DisconnectAsync(true, ct);
        return liste;
    }

    static async Task OrdnerLesenAsync(ImapClient client, IMailFolder ordner, bool istSpam, int anzahl, List<PostfachMail> liste, CancellationToken ct)
    {
        await ordner.OpenAsync(FolderAccess.ReadOnly, ct);
        if (ordner.Count == 0) { await ordner.CloseAsync(false, ct); return; }
        var von = Math.Max(0, ordner.Count - anzahl);
        var items = MessageSummaryItems.Envelope | MessageSummaryItems.Flags | MessageSummaryItems.PreviewText | MessageSummaryItems.InternalDate;
        if ((client.Capabilities & ImapCapabilities.GMailExt1) != 0) items |= MessageSummaryItems.GMailLabels;
        var anfrage = new FetchRequest(items) { Headers = new HeaderSet([HeaderId.ListUnsubscribe]) };
        foreach (var s in await ordner.FetchAsync(von, -1, anfrage, ct))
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
            liste.Add(new PostfachMail(ordner.FullName, kopf));
        }
        await ordner.CloseAsync(false, ct);
    }
}
