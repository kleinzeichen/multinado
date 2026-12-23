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
    /// <summary>Löscht endgültig und gibt die UIDs zurück, die tatsächlich gelöscht wurden (übersprungene fehlen).</summary>
    Task<IReadOnlyList<uint>> EndgueltigLoeschenAsync(string ordner, IReadOnlyList<uint> uids, CancellationToken ct);
    /// <summary>Versieht Mails mit einem Kennzeichen (IMAP-Keyword, bei Gmail ein Label; erlaubt der Server keine eigenen Keywords: Fähnchen). Verschiebt und löscht nichts.</summary>
    Task MarkierenAsync(string ordner, IReadOnlyList<uint> uids, string kennzeichen, CancellationToken ct);
    /// <summary>Aktuelle Kennzeichen (Keywords, bei Gmail Labels) der angegebenen Mails, nur lesend.</summary>
    Task<IReadOnlyDictionary<uint, IReadOnlyList<string>>> KennzeichenAsync(string ordner, IReadOnlyList<uint> uids, CancellationToken ct);
    /// <summary>Message-ID der angegebenen Mails (nur die Kopfzeile), nur lesend.</summary>
    Task<IReadOnlyDictionary<uint, string>> MessageIdsAsync(string ordner, IReadOnlyList<uint> uids, CancellationToken ct);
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

    /// <summary>Server ohne SPECIAL-USE: Spam-Ordner an üblichen Namen erkennen.</summary>
    async Task<IMailFolder?> SpamNachNameAsync(CancellationToken ct)
    {
        string[] namen = ["Spam", "Junk", "Junk-E-Mail", "Junk E-Mail", "Junk Email", "Junk-Mail", "Bulk Mail"];
        foreach (var basis in new[] { _client.GetFolder(_client.PersonalNamespaces[0]), _client.Inbox })
            foreach (var n in namen)
                try { return await basis.GetSubfolderAsync(n, ct); } catch (FolderNotFoundException) { } catch (ImapCommandException) { }
        return null;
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
        if ((Junk() ?? await SpamNachNameAsync(ct)) is { } j) l.Add(new(j.FullName, OrdnerArt.Spam));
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

    public async Task<IReadOnlyList<uint>> EndgueltigLoeschenAsync(string ordner, IReadOnlyList<uint> uids, CancellationToken ct)
    {
        if (uids.Count == 0) return [];
        var f = await OeffnenAsync(ordner, FolderAccess.ReadWrite, ct);
        var ids = uids.Select(u => new UniqueId(f.UidValidity, u)).ToList();
        if ((_client.Capabilities & ImapCapabilities.GMailExt1) != 0)
        {
            // Gmail: Ordner sind Labels, eine Mail kann zugleich im Posteingang oder unter weiteren Labels liegen. Löschen ginge nur über den
            // Gmail-Papierkorb und nähme sie überall weg. Darum nur Mails löschen, die außer dem Multinado-Papierkorb kein Label tragen
            // (Ausnahme: das automatische „Wichtig“-Label von Gmail). Gmail selbst leert seinen Papierkorb nach 30 Tagen.
            var infos = await f.FetchAsync(ids, MessageSummaryItems.UniqueId | MessageSummaryItems.GMailLabels, ct);
            var frei = infos.Where(i => i.GMailLabels is not null && i.GMailLabels.All(l => l is "\\Important" || string.Equals(l, ordner, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(l, Ausfuehrung.Kennzeichen, StringComparison.OrdinalIgnoreCase)))
                .Select(i => i.UniqueId).ToList();
            if (frei.Count == 0) return [];
            var trash = _client.GetFolder(SpecialFolder.Trash) ?? throw new InvalidOperationException("Gmail-Papierkorb nicht gefunden.");
            await f.MoveToAsync(frei, trash, ct);
            return frei.Select(u => u.Id).ToList();
        }
        await f.StoreAsync(ids, new StoreFlagsRequest(StoreAction.Add, MessageFlags.Deleted) { Silent = true }, ct);
        if ((_client.Capabilities & ImapCapabilities.UidPlus) != 0) await f.ExpungeAsync(ids, ct);
        else await f.ExpungeAsync(ct);   // nur im eigenen Multinado-Papierkorb
        return uids;
    }

    public async Task<IReadOnlyDictionary<uint, IReadOnlyList<string>>> KennzeichenAsync(string ordner, IReadOnlyList<uint> uids, CancellationToken ct)
    {
        var d = new Dictionary<uint, IReadOnlyList<string>>();
        if (uids.Count == 0) return d;
        var f = await OeffnenAsync(ordner, FolderAccess.ReadOnly, ct);
        var items = MessageSummaryItems.UniqueId | MessageSummaryItems.Flags;
        if ((_client.Capabilities & ImapCapabilities.GMailExt1) != 0) items |= MessageSummaryItems.GMailLabels;
        foreach (var teil in uids.Chunk(2000))
            foreach (var s in await f.FetchAsync(teil.Select(u => new UniqueId(f.UidValidity, u)).ToList(), items, ct))
            {
                var l = new List<string>();
                if (s.Keywords is not null) l.AddRange(s.Keywords);
                if (s.GMailLabels is not null) l.AddRange(s.GMailLabels);
                d[s.UniqueId.Id] = l;
            }
        return d;
    }

    public async Task<IReadOnlyDictionary<uint, string>> MessageIdsAsync(string ordner, IReadOnlyList<uint> uids, CancellationToken ct)
    {
        var d = new Dictionary<uint, string>();
        if (uids.Count == 0) return d;
        var f = await OeffnenAsync(ordner, FolderAccess.ReadOnly, ct);
        var anfrage = new FetchRequest(MessageSummaryItems.UniqueId) { Headers = new HeaderSet([MimeKit.HeaderId.MessageId]) };
        foreach (var teil in uids.Chunk(1000))
            foreach (var s in await f.FetchAsync(teil.Select(u => new UniqueId(f.UidValidity, u)).ToList(), anfrage, ct))
                if (s.Headers?[MimeKit.HeaderId.MessageId] is { Length: > 0 } mid) d[s.UniqueId.Id] = (MimeKit.Utils.MimeUtils.EnumerateReferences(mid).FirstOrDefault() ?? mid).Trim().Trim('<', '>');
        return d;
    }

    public async Task MarkierenAsync(string ordner, IReadOnlyList<uint> uids, string kennzeichen, CancellationToken ct)
    {
        if (uids.Count == 0) return;
        var f = await OeffnenAsync(ordner, FolderAccess.ReadWrite, ct);
        var ids = uids.Select(u => new UniqueId(f.UidValidity, u)).ToList();
        if ((_client.Capabilities & ImapCapabilities.GMailExt1) != 0)
            await f.StoreAsync(ids, new StoreLabelsRequest(StoreAction.Add, [kennzeichen]) { Silent = true }, ct);
        else if (f.AcceptedFlags.HasFlag(MessageFlags.UserDefined) || f.PermanentKeywords.Contains(kennzeichen) || f.PermanentFlags.HasFlag(MessageFlags.UserDefined))
            await f.StoreAsync(ids, new StoreFlagsRequest(StoreAction.Add, [kennzeichen]) { Silent = true }, ct);
        else
            await f.StoreAsync(ids, new StoreFlagsRequest(StoreAction.Add, MessageFlags.Flagged) { Silent = true }, ct);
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
        var geliefert = 0;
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
                // gezählt wird, was angefragt wurde (sonst endlose Schleife, wenn ein Server zu einer UID nie Daten liefert);
                // nicht gelieferte UIDs bleiben unbekannt und werden beim nächsten Abruf erneut versucht
                neu += paket.Count;
                geliefert += koepfe.Count;
                fortschritt?.Invoke(neu, gesamtOffen);
            }
        }
        return new AbgleichErgebnis(geliefert, offen.Sum(x => x.Uids.Count), entfernt);
    }

    /// <summary>
    /// Einmal je Abruf, unmittelbar vor dem Aufräumen: Kennzeichen aller bekannten Mails nachladen (ein später gesetztes „behalten“ muss wirken)
    /// und fehlende Message-IDs nachtragen (Bestand aus älteren Versionen), damit zurückgeholte Mails erkannt werden. Nur lesend.
    /// </summary>
    public static async Task AuffrischenAsync(IPostfachVerbindung v, MailRepository repo, long kontoId, string papierkorbName, CancellationToken ct)
    {
        foreach (var o in await v.OrdnerAsync(papierkorbName, ct).ConfigureAwait(false))
        {
            var stand = repo.Stand(kontoId, o.Name);
            var (validity, uids) = await v.UidsAsync(o.Name, ct).ConfigureAwait(false);
            if (stand is null || stand.UidValidity != validity) continue;   // neu nummeriert: erst der nächste Abgleich bringt Ordnung
            var server = uids.ToHashSet();
            var bekannt = repo.Uids(kontoId, o.Name).Where(server.Contains).ToList();
            if (bekannt.Count == 0) continue;
            repo.KennzeichenAbgleichen(kontoId, o.Name, await v.KennzeichenAsync(o.Name, bekannt, ct).ConfigureAwait(false), Ausfuehrung.Kennzeichen);
            var ohne = repo.UidsOhneMessageId(kontoId, o.Name).Where(server.Contains).ToList();
            if (ohne.Count > 0) repo.MessageIdsSetzen(kontoId, o.Name, await v.MessageIdsAsync(o.Name, ohne, ct).ConfigureAwait(false));
        }
        // Alles im Papierkorb merken, auch was der Nutzer selbst hineingezogen hat: holt er es zurück, bleibt es
        repo.PapierkorbMerken(kontoId, DateTimeOffset.Now);
    }
}

/// <summary>Ergebnis des Ausführens auf einem Postfach: die Ids (aus dem lokalen Bestand) der tatsächlich bearbeiteten Mails.</summary>
public sealed record AusfuehrErgebnis(IReadOnlyList<long> VerschobenIds, IReadOnlyList<long> GeloeschtIds, IReadOnlyList<long> ZurueckIds)
{
    public int Verschoben => VerschobenIds.Count;
    public int Geloescht => GeloeschtIds.Count;
    public int Zurueck => ZurueckIds.Count;
    public IReadOnlyList<long> MarkiertIds { get; init; } = [];
    /// <summary>Meldung des Servers, wenn er das Kennzeichen abgelehnt hat.</summary>
    public string? MarkierFehler { get; init; }
}

/// <summary>
/// Setzt Entscheidungen auf dem Server um. Harte Schutzregeln: in den Papierkorb nur Mails, die nicht schon dort liegen;
/// endgültig gelöscht werden nur Mails aus dem Multinado-Papierkorb; Zurückholen nur aus dem Multinado-Papierkorb.
/// </summary>
public static class Ausfuehrung
{
    public static async Task<AusfuehrErgebnis> AusfuehrenAsync(IPostfachVerbindung v, MailRepository repo, long kontoId, string papierkorbName,
        IReadOnlyCollection<GespeicherteMail> inPapierkorb, IReadOnlyCollection<GespeicherteMail> loeschen, IReadOnlyCollection<GespeicherteMail> zurueck,
        CancellationToken ct, Func<bool>? darf = null, Action<Aktion, IReadOnlyList<GespeicherteMail>>? erledigt = null,
        IReadOnlyCollection<GespeicherteMail>? markieren = null)
    {
        // darf: vor jedem Paket erneut gefragt (z. B. ob das Postfach inzwischen auf „Nur Vorschau“ steht); erledigt: nach jedem Paket
        void Pruefen() { ct.ThrowIfCancellationRequested(); if (darf is not null && !darf()) throw new OperationCanceledException("Ausführen nicht mehr erlaubt."); }
        List<long> verschoben = [], geloescht = [], zurueckgeholt = [], markiert = [];
        string? MarkierFehler = null;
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
        // Markieren zuerst: verändert nichts an Ort und Bestand der Mails
        foreach (var gruppe in (markieren ?? []).Where(m => m.KontoId == kontoId && !m.Papierkorb && !Markiert(m)).GroupBy(m => m.Ordner))
        {
            if (!await Gueltig(gruppe.Key).ConfigureAwait(false)) continue;
            foreach (var paket in gruppe.Chunk(Abgleich.Paket))
            {
                Pruefen();
                try { await v.MarkierenAsync(gruppe.Key, paket.Select(m => m.Uid).ToList(), Kennzeichen, ct).ConfigureAwait(false); }
                catch (Exception ex) when (ex is MailKit.Net.Imap.ImapCommandException or InvalidOperationException or NotSupportedException)
                {
                    // Server lehnt das Kennzeichen ab: nicht das ganze Aufräumen daran scheitern lassen
                    MarkierFehler = ex.Message;
                    continue;
                }
                repo.KennzeichenErgaenzen(paket.Select(m => m.Id), Kennzeichen);
                markiert.AddRange(paket.Select(m => m.Id));
                erledigt?.Invoke(Aktion.Markieren, paket);
            }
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
                    Pruefen();
                    repo.VerschiebenMerken(kontoId, paket.Select(m => m.Kopf.MessageId), DateTimeOffset.Now);   // vorher: auch bei Abbruch danach bekannt
                    await v.VerschiebenAsync(gruppe.Key, paket.Select(m => m.Uid).ToList(), korb, ct).ConfigureAwait(false);
                    repo.Entfernen(kontoId, gruppe.Key, paket.Select(m => m.Uid));
                    verschoben.AddRange(paket.Select(m => m.Id));
                    erledigt?.Invoke(Aktion.InPapierkorb, paket);
                }
            }
        }
        if (korb is not null && await Gueltig(korb).ConfigureAwait(false))
        {
            foreach (var paket in loeschen.Where(m => m.KontoId == kontoId && m.Papierkorb && m.Ordner == korb).Chunk(Abgleich.Paket))
            {
                Pruefen();
                var weg = (await v.EndgueltigLoeschenAsync(korb, paket.Select(m => m.Uid).ToList(), ct).ConfigureAwait(false)).ToHashSet();
                var fertig = paket.Where(m => weg.Contains(m.Uid)).ToList();
                repo.Entfernen(kontoId, korb, fertig.Select(m => m.Uid));
                geloescht.AddRange(fertig.Select(m => m.Id));
                if (fertig.Count > 0) erledigt?.Invoke(Aktion.Loeschen, fertig);
            }
            foreach (var paket in zurueck.Where(m => m.KontoId == kontoId && m.Papierkorb && m.Ordner == korb).Chunk(Abgleich.Paket))
            {
                Pruefen();
                repo.VerschiebenMerken(kontoId, paket.Select(m => m.Kopf.MessageId), DateTimeOffset.Now);   // damit sie danach im Posteingang bleibt
                await v.VerschiebenAsync(korb, paket.Select(m => m.Uid).ToList(), eingang, ct).ConfigureAwait(false);
                repo.Entfernen(kontoId, korb, paket.Select(m => m.Uid));
                zurueckgeholt.AddRange(paket.Select(m => m.Id));
                erledigt?.Invoke(Aktion.Zurueckgeholt, paket);
            }
        }
        return new AusfuehrErgebnis(verschoben, geloescht, zurueckgeholt) { MarkiertIds = markiert, MarkierFehler = MarkierFehler };
    }

    /// <summary>Kennzeichen für „Spam-Verdacht: nur markieren“ (wie im Vorläufer-Skript als Label „SpamVerdacht“).</summary>
    public const string Kennzeichen = "SpamVerdacht";

    /// <summary>Trägt die Mail das Kennzeichen schon (dann nicht erneut markieren)?</summary>
    public static bool Markiert(GespeicherteMail m) => (m.Kopf.Kennzeichen ?? []).Any(k => k.Equals(Kennzeichen, StringComparison.OrdinalIgnoreCase));
}
