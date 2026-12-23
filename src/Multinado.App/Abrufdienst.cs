using System.Windows;
using Multinado.Data;
using Multinado.Domain;
using Multinado.Mail;

namespace Multinado.App;

/// <summary>
/// Liest die Postfächer im Hintergrund ein: je Postfach in Schritten (Einstellung abruf.anzahl_mails), automatisch weiter, bis der ganze
/// Bestand eingelesen ist. Läuft unabhängig von der gezeigten Seite. Ereignisse kommen immer auf dem UI-Thread an.
/// </summary>
internal static class Abrufdienst
{
    /// <summary>Statuszeile hat sich geändert (häufig, nur Text neu setzen).</summary>
    public static event Action? StatusGeaendert;
    /// <summary>Der lokale Bestand hat sich geändert (nach jedem Schritt; Liste neu laden).</summary>
    public static event Action? BestandGeaendert;

    public static bool Laeuft { get; private set; }
    public static string Status { get; private set; } = "";
    static CancellationTokenSource? s_cts;
    static volatile bool s_geaendert;

    static void Auf(Action a)
    {
        var d = Application.Current?.Dispatcher;
        if (d is null) return;
        if (d.CheckAccess()) a(); else d.BeginInvoke(a);
    }

    static void Melden(string text) { Status = text; Auf(() => StatusGeaendert?.Invoke()); }
    static void Bestand() => Auf(() => BestandGeaendert?.Invoke());

    /// <summary>Startet einen Abruf (alle aktiven Postfächer oder nur eines). Gibt false zurück, wenn schon einer läuft.</summary>
    public static async Task<bool> StartenAsync(long? nurKonto = null)
    {
        if (Laeuft) return false;
        Laeuft = true;
        s_geaendert = false;
        s_cts = new CancellationTokenSource();
        var ct = s_cts.Token;
        Melden("Abruf läuft …");
        try { Melden(await Task.Run(() => LaufAsync(nurKonto, ct), ct)); }
        catch (OperationCanceledException) { Melden("Abruf angehalten. Bereits eingelesene Mails bleiben erhalten; beim nächsten Abruf geht es dort weiter."); }
        catch (Exception ex) { Absturzdienst.Ablegen(ex); Melden("Abruf abgebrochen: " + ex.Message); }
        finally
        {
            Laeuft = false;
            s_cts.Dispose(); s_cts = null;
            var geaendert = s_geaendert;
            Auf(() => { StatusGeaendert?.Invoke(); if (geaendert) BestandGeaendert?.Invoke(); });
        }
        return true;
    }

    public static void Anhalten() => s_cts?.Cancel();

    static async Task<string> LaufAsync(long? nurKonto, CancellationToken ct)
    {
        var meldungen = new List<string>();
        var schritt = Math.Clamp(App.Einstellungen.Ganzzahl("abruf.anzahl_mails"), 100, 20000);
        var konten = App.Konten.Alle().Where(k => k.Aktiv && (nurKonto is null || k.Id == nurKonto)).ToList();
        if (konten.Count == 0) return "Kein eingeschaltetes Postfach. Lege unter „Postfächer“ ein Postfach an.";
        long? lauf = null;   // ein Protokoll-Lauf je Abruf, angelegt beim ersten Eintrag
        foreach (var k in konten)
        {
            ct.ThrowIfCancellationRequested();
            var pw = Passwortschutz.Lesen(k.PasswortGeschuetzt);
            if (pw is null) { meldungen.Add($"{k.Name}: kein Passwort gespeichert."); continue; }
            try
            {
                Melden($"{k.Name}: Verbindung wird aufgebaut …");
                await using var v = await ImapVerbindung.OeffnenAsync(new ImapZugang(k.ImapServer, k.ImapPort, k.Ssl, k.Benutzer, pw), ct);
                var neu = 0;
                var entfernt = 0;
                AbgleichErgebnis e;
                do
                {
                    var bisher = neu;
                    e = await Abgleich.AusfuehrenAsync(v, App.Mails, k.Id, k.PapierkorbOrdner, schritt,
                        (n, gesamt) => { if (n > 0) s_geaendert = true; Melden($"{k.Name}: {bisher + n:N0} Mails eingelesen, noch {Math.Max(0, gesamt - n):N0} offen …"); }, ct);
                    neu += e.Neu;
                    entfernt += e.Entfernt;
                    if (e.Neu > 0 || e.Entfernt > 0) { s_geaendert = true; Bestand(); }
                } while (e.Offen > 0 && e.Neu > 0);
                App.Konten.AbrufVermerken(k.Id, DateTimeOffset.Now);
                lauf = Protokollieren(k, lauf);
                var stand = App.Mails.Fortschritt().GetValueOrDefault(k.Id);
                meldungen.Add($"{k.Name}: {stand.Lokal:N0} Mails im Bestand" + (neu > 0 ? $", {neu:N0} neu eingelesen" : ", nichts Neues") +
                    (entfernt > 0 ? $", {entfernt:N0} nicht mehr auf dem Server" : "") + ".");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { meldungen.Add($"{k.Name}: {ImapDienst.Fehlertext(ex)}"); }
        }
        return $"Abruf beendet um {DateTime.Now:HH:mm} Uhr. " + string.Join(" ", meldungen);
    }

    /// <summary>Schreibt ins Protokoll nur Mails, deren Einordnung oder Ergebnis sich seit dem letzten Eintrag geändert hat.</summary>
    static long? Protokollieren(Konto k, long? lauf)
    {
        if (!App.Einstellungen.Wahrheit("protokoll.aktiv")) return lauf;
        var mails = App.Mails.Alle(k.Id);
        var auswertung = Auswertung.Erstellen(mails);
        var neu = new List<(long KontoId, MailKopf Kopf, Entscheidung E, bool Vorschau)>();
        var staende = new List<(long, string)>();
        foreach (var (m, e) in mails.Zip(auswertung))
        {
            var st = $"{e.Einordnung.Kategorie.Name}|{e.Aktion}";
            if (st == m.Protokolliert) continue;
            neu.Add((k.Id, m.Kopf, e, true));
            staende.Add((m.Id, st));
        }
        if (neu.Count == 0) return lauf;
        lauf ??= App.Protokoll.NeuerLauf("Abruf");
        App.Protokoll.SchreibenViele(lauf, neu);
        App.Mails.ProtokolliertSetzen(staende);
        return lauf;
    }
}

/// <summary>Wendet die aktuellen Regeln, Einordnungen und Fristen auf eine Liste von Mails an.</summary>
internal static class Auswertung
{
    public static List<Entscheidung> Erstellen(IReadOnlyList<GespeicherteMail> mails)
    {
        var regeln = App.Regeln.Alle();
        var kategorien = App.Kategorien.Alle().ToDictionary(k => k.Id);
        var tage = App.Einstellungen.Ganzzahl("fristen.papierkorb_tage");
        var kiAufraeumen = App.Einstellungen.Wahrheit("ki.darf_aufraeumen");
        var jetzt = DateTimeOffset.Now;
        return mails.Select(m => Bewertung.Entscheiden(m, regeln, kategorien, jetzt, tage, kiAufraeumen)).ToList();
    }
}
