using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using Multinado.Data;
using Multinado.Domain;

namespace Multinado.Mail;

public enum OrdnerArt { Posteingang, Spam, Papierkorb }

/// <summary>Ein Ordner auf dem Server mit vollem Namen (z. B. „INBOX“, „Spam“, „INBOX.Multinado-Papierkorb“).</summary>
public sealed record OrdnerInfo(string Name, OrdnerArt Art);

/// <summary>
/// Was Multinado auf einem Postfach tun kann. Die echte Umsetzung ist <see cref="ImapVerbindung"/>; Tests verwenden ein Postfach im Speicher,
/// damit Verschieben und Löschen nie an echten Mails ausprobiert werden müssen.
/// </summary>
public interface IPostfachVerbindung : IAsyncDisposable
{
    /// <summary>Posteingang, Spam-Ordner (falls vorhanden) und Multinado-Papierkorb (falls vorhanden).</summary>
    Task<IReadOnlyList<OrdnerInfo>> OrdnerAsync(string papierkorbName, CancellationToken ct);
    /// <summary>UIDVALIDITY und alle UIDs des Ordners, die nicht zum Löschen vorgemerkt sind.</summary>
    Task<(uint UidValidity, IReadOnlyList<uint> Uids)> UidsAsync(string ordner, CancellationToken ct);
    Task<IReadOnlyList<PostfachMail>> KoepfeAsync(string ordner, bool spam, IReadOnlyList<uint> uids, CancellationToken ct);
    /// <summary>Legt den Multinado-Papierkorb an, falls er fehlt, und gibt seinen vollen Namen zurück.</summary>
    Task<string> PapierkorbAnlegenAsync(string name, CancellationToken ct);
    Task VerschiebenAsync(string von, IReadOnlyList<uint> uids, string nach, CancellationToken ct);
    /// <summary>Löscht Mails endgültig. Wird nur für den Multinado-Papierkorb aufgerufen.</summary>
    Task EndgueltigLoeschenAsync(string ordner, IReadOnlyList<uint> uids, CancellationToken ct);
}

/// <summary>IMAP-Umsetzung mit MailKit. Lesen immer nur lesend geöffnet (Mails bleiben ungelesen).</summary>
public sealed class ImapVerbindung : IPostfachVerbindung
{
    readonly ImapClient _client;
    ImapVerbindung(ImapClient c) => _client = c;

    public static async Task<ImapVerbindung> OeffnenAsync(ImapZugang z, CancellationToken ct) => new(await ImapDienst.VerbindenAsync(z, ct));

    public async ValueTask DisposeAsync()
    {
        try { if (_client.IsConnected) await _client.DisconnectAsync(true); } catch { }
        _client.Dispose();
    }

    IMailFolder? Junk()
    {
        if ((_client.Capabilities & (ImapCapabilities.SpecialUse | ImapCapabilities.XList)) == 0) return null;
        try { return _client.GetFolder(SpecialFolder.Junk); } catch { return null; }
    }

    async Task<IMailFolder?> PapierkorbSuchenAsync(string name, CancellationToken ct)
    {
        var wurzel = _client.GetFolder(_client.PersonalNamespaces[0]);
        try { return await wurzel.GetSubfolderAsync(name, ct); } catch (FolderNotFoundException) { }
        // manche Server legen eigene Ordner unterhalb von INBOX an
        try { return await _client.Inbox.GetSubfolderAsync(name, ct); } catch (FolderNotFoundException) { }
        return null;
    }

    public async Task<IReadOnlyList<OrdnerInfo>> OrdnerAsync(string papierkorbName, CancellationToken ct)
    {
        var l = new List<OrdnerInfo> { new(_client.Inbox.FullName, OrdnerArt.Posteingang) };
        if (Junk() is { } j) l.Add(new(j.FullName, OrdnerArt.Spam));
        if (await PapierkorbSuchenAsync(papierkorbName, ct) is { } p) l.Add(new(p.FullName, OrdnerArt.Papierkorb));
        return l;
    }

    async Task<IMailFolder> OeffnenAsync(string name, FolderAccess zugriff, CancellationToken ct)
    {
        var f = await _client.GetFolderAsync(name, ct);
        if (!f.IsOpen || f.Access < zugriff) await f.OpenAsync(zugriff, ct);
        return f;
    }

    public async Task<(uint UidValidity, IReadOnlyList<uint> Uids)> UidsAsync(string ordner, CancellationToken ct)
    {
        var f = await OeffnenAsync(ordner, FolderAccess.ReadOnly, ct);
        var uids = f.Count == 0 ? [] : (await f.SearchAsync(SearchQuery.NotDeleted, ct)).Select(u => u.Id).ToList();
        return (f.UidValidity, uids);
    }

    public async Task<IReadOnlyList<PostfachMail>> KoepfeAsync(string ordner, bool spam, IReadOnlyList<uint> uids, CancellationToken ct)
    {
        var f = await OeffnenAsync(ordner, FolderAccess.ReadOnly, ct);
        var l = new List<PostfachMail>();
        await ImapDienst.KoepfeLesenAsync(_client, f, spam, uids.Select(u => new UniqueId(f.UidValidity, u)).ToList(), l, ct);
        return l;
    }

    public async Task<string> PapierkorbAnlegenAsync(string name, CancellationToken ct)
    {
        if (await PapierkorbSuchenAsync(name, ct) is { } da) return da.FullName;
        var wurzel = _client.GetFolder(_client.PersonalNamespaces[0]);
        var neu = await wurzel.CreateAsync(name, true, ct) ?? throw new InvalidOperationException($"Der Server hat den Ordner „{name}“ nicht angelegt.");
        try { await neu.SubscribeAsync(ct); } catch { }
        return neu.FullName;
    }

    public async Task VerschiebenAsync(string von, IReadOnlyList<uint> uids, string nach, CancellationToken ct)
    {
        if (uids.Count == 0) return;
        var quelle = await OeffnenAsync(von, FolderAccess.ReadWrite, ct);
        var ziel = await _client.GetFolderAsync(nach, ct);
        // MailKit nutzt MOVE, sonst COPY + \Deleted (+ UID EXPUNGE bei UIDPLUS). Ohne UIDPLUS bleiben die Originale als gelöscht markiert
        // stehen; Multinado blendet sie aus (Suche NOT DELETED) und ruft bewusst kein allgemeines EXPUNGE im Posteingang auf.
        await quelle.MoveToAsync(uids.Select(u => new UniqueId(quelle.UidValidity, u)).ToList(), ziel, ct);
    }

    public async Task EndgueltigLoeschenAsync(string ordner, IReadOnlyList<uint> uids, CancellationToken ct)
    {
        if (uids.Count == 0) return;
        var f = await OeffnenAsync(ordner, FolderAccess.ReadWrite, ct);
        var ids = uids.Select(u => new UniqueId(f.UidValidity, u)).ToList();
        if ((_client.Capabilities & ImapCapabilities.GMailExt1) != 0)
        {
            // Gmail: Löschen in einem Label entfernt nur das Label; endgültig weg sind Mails erst über den Gmail-Papierkorb.
            var trash = _client.GetFolder(SpecialFolder.Trash) ?? throw new InvalidOperationException("Gmail-Papierkorb nicht gefunden.");
            await f.MoveToAsync(ids, trash, ct);
            return;
        }
        await f.AddFlagsAsync(ids, MessageFlags.Deleted, true, ct);
        if ((_client.Capabilities & ImapCapabilities.UidPlus) != 0) await f.ExpungeAsync(ids, ct);
        else await f.ExpungeAsync(ct);   // nur im eigenen Multinado-Papierkorb
    }
}

/// <summary>Ergebnis eines Abgleichs: neu eingelesene Mails, noch nicht eingelesene, nicht mehr vorhandene.</summary>
public sealed record AbgleichErgebnis(int Neu, int Offen, int Entfernt);

/// <summary>
/// Gleicht den lokalen Bestand eines Postfachs mit dem Server ab. Neue Mails werden schrittweise eingelesen (neueste zuerst, je Ordner
/// lückenlos von oben), höchstens <c>maxNeu</c> je Aufruf; der Rest folgt beim nächsten Aufruf. Mails, die es auf dem Server nicht mehr gibt,
/// werden aus dem Bestand entfernt. Auf dem Server wird dabei nichts verändert.
/// </summary>
public static class Abgleich
{
    public const int Paket = 200;

    public static async Task<AbgleichErgebnis> AusfuehrenAsync(IPostfachVerbindung v, MailRepository repo, long kontoId, string papierkorbName,
        int maxNeu, Action<int, int>? fortschritt, CancellationToken ct)
    {
        var ordner = await v.OrdnerAsync(papierkorbName, ct).ConfigureAwait(false);
        var entfernt = repo.AndereOrdnerVergessen(kontoId, ordner.Select(o => o.Name).ToList());
        var offen = new List<(OrdnerInfo Ordner, Queue<uint> Uids)>();
        foreach (var o in ordner)
        {
            var (validity, uids) = await v.UidsAsync(o.Name, ct).ConfigureAwait(false);
            var stand = repo.Stand(kontoId, o.Name);
            if (stand is not null && stand.UidValidity != validity) entfernt += repo.OrdnerLeeren(kontoId, o.Name);   // Server hat die Nummerierung neu vergeben
            repo.StandSetzen(kontoId, o.Name, validity, uids.Count);
            var bekannt = repo.Uids(kontoId, o.Name);
            var server = uids.ToHashSet();
            var weg = bekannt.Where(u => !server.Contains(u)).ToList();
            if (weg.Count > 0) { repo.Entfernen(kontoId, o.Name, weg); entfernt += weg.Count; }
            offen.Add((o, new Queue<uint>(uids.Where(u => !bekannt.Contains(u)).OrderByDescending(u => u))));
        }
        // Papierkorb zuerst (für die Löschfristen), dann Posteingang und Spam abwechselnd in Paketen
        offen = [.. offen.OrderBy(x => x.Ordner.Art == OrdnerArt.Papierkorb ? 0 : 1)];
        var neu = 0;
        var gesamtOffen = offen.Sum(x => x.Uids.Count);
        while (neu < maxNeu && offen.Any(x => x.Uids.Count > 0))
        {
            foreach (var (o, q) in offen)
            {
                if (q.Count == 0 || neu >= maxNeu) continue;
                ct.ThrowIfCancellationRequested();
                var paket = new List<uint>();
                while (q.Count > 0 && paket.Count < Math.Min(Paket, maxNeu - neu)) paket.Add(q.Dequeue());
                var koepfe = await v.KoepfeAsync(o.Name, o.Art == OrdnerArt.Spam, paket, ct).ConfigureAwait(false);
                repo.Einfuegen(kontoId, koepfe, o.Art == OrdnerArt.Papierkorb, DateTimeOffset.Now);
                neu += paket.Count;
                fortschritt?.Invoke(neu, gesamtOffen);
            }
        }
        return new AbgleichErgebnis(neu, offen.Sum(x => x.Uids.Count), entfernt);
    }
}

/// <summary>Ergebnis des Ausführens auf einem Postfach.</summary>
public sealed record AusfuehrErgebnis(int Verschoben, int Geloescht, int Zurueck);

/// <summary>
/// Setzt Entscheidungen auf dem Server um. Harte Schutzregeln: in den Papierkorb nur Mails, die nicht schon dort liegen;
/// endgültig gelöscht werden nur Mails aus dem Multinado-Papierkorb; Zurückholen nur aus dem Multinado-Papierkorb.
/// </summary>
public static class Ausfuehrung
{
    public static async Task<AusfuehrErgebnis> AusfuehrenAsync(IPostfachVerbindung v, MailRepository repo, long kontoId, string papierkorbName,
        IReadOnlyCollection<GespeicherteMail> inPapierkorb, IReadOnlyCollection<GespeicherteMail> loeschen, IReadOnlyCollection<GespeicherteMail> zurueck,
        CancellationToken ct)
    {
        int verschoben = 0, geloescht = 0, zurueckgeholt = 0;
        var ordner = await v.OrdnerAsync(papierkorbName, ct).ConfigureAwait(false);
        var eingang = ordner.First(o => o.Art == OrdnerArt.Posteingang).Name;
        var korb = ordner.FirstOrDefault(o => o.Art == OrdnerArt.Papierkorb)?.Name;
        // Hat der Server einen Ordner neu nummeriert (UIDVALIDITY geändert), gehören die gespeicherten UIDs zu anderen Mails: diesen Ordner nicht anfassen
        var gueltig = new Dictionary<string, bool>();
        async Task<bool> Gueltig(string o)
        {
            if (gueltig.TryGetValue(o, out var g)) return g;
            var stand = repo.Stand(kontoId, o);
            var (validity, _) = await v.UidsAsync(o, ct).ConfigureAwait(false);
            return gueltig[o] = stand is not null && stand.UidValidity == validity;
        }
        var zuVerschieben = inPapierkorb.Where(m => m.KontoId == kontoId && !m.Papierkorb && m.Ordner != korb).ToList();
        if (zuVerschieben.Count > 0)
        {
            korb ??= await v.PapierkorbAnlegenAsync(papierkorbName, ct).ConfigureAwait(false);
            foreach (var gruppe in zuVerschieben.GroupBy(m => m.Ordner))
            {
                if (!await Gueltig(gruppe.Key).ConfigureAwait(false)) continue;
                foreach (var paket in gruppe.Chunk(Abgleich.Paket))
                {
                    ct.ThrowIfCancellationRequested();
                    await v.VerschiebenAsync(gruppe.Key, paket.Select(m => m.Uid).ToList(), korb, ct).ConfigureAwait(false);
                    repo.Entfernen(kontoId, gruppe.Key, paket.Select(m => m.Uid));
                    verschoben += paket.Length;
                }
            }
        }
        if (korb is not null && await Gueltig(korb).ConfigureAwait(false))
        {
            foreach (var paket in loeschen.Where(m => m.KontoId == kontoId && m.Papierkorb && m.Ordner == korb).Chunk(Abgleich.Paket))
            {
                ct.ThrowIfCancellationRequested();
                await v.EndgueltigLoeschenAsync(korb, paket.Select(m => m.Uid).ToList(), ct).ConfigureAwait(false);
                repo.Entfernen(kontoId, korb, paket.Select(m => m.Uid));
                geloescht += paket.Length;
            }
            foreach (var paket in zurueck.Where(m => m.KontoId == kontoId && m.Papierkorb && m.Ordner == korb).Chunk(Abgleich.Paket))
            {
                ct.ThrowIfCancellationRequested();
                await v.VerschiebenAsync(korb, paket.Select(m => m.Uid).ToList(), eingang, ct).ConfigureAwait(false);
                repo.Entfernen(kontoId, korb, paket.Select(m => m.Uid));
                zurueckgeholt += paket.Length;
            }
        }
        return new AusfuehrErgebnis(verschoben, geloescht, zurueckgeholt);
    }
}
