using System.Collections.Concurrent;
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

    /// <summary>Neue Mails, die dir vorgelegt werden (Absender, Betreff); für den Hinweis im Infobereich.</summary>
    public static event Action<IReadOnlyList<MailKopf>>? NeueWichtige;
    /// <summary>Ein Postfach konnte nicht abgerufen werden (Name, Fehlertext), z. B. weil das Passwort nicht mehr stimmt.</summary>
    public static event Action<string, string>? AbrufFehler;
    /// <summary>Letzter Fehler je Postfach seit Programmstart (gelöscht nach einem erfolgreichen Abruf).</summary>
    public static readonly System.Collections.Concurrent.ConcurrentDictionary<long, string> LetzteFehler = new();

    public static bool Laeuft { get; private set; }
    public static string Status { get; private set; } = "";
    static CancellationTokenSource? s_cts;
    static volatile bool s_geaendert, s_nochmal;
    // Aufträge aus der Übersicht; werden beim nächsten Abruf des jeweiligen Postfachs ausgeführt
    // Wert = laufende Auftragsnummer. Ein Auftrag gilt für genau den nächsten Abruf: Was beim Start eines Abrufs schon vorlag und danach
    // nicht ausgeführt werden konnte (Postfach nicht erreichbar, ausgeschaltet, auf „Nur Vorschau“, angehalten), wird verworfen und gemeldet,
    // damit nicht Stunden später unerwartet gelöscht wird.
    static readonly ConcurrentDictionary<long, long> s_zurueck = new(), s_wegwerfen = new(), s_loeschen = new();
    static long s_auftragNr;
    static long? s_lauf;   // Protokoll-Lauf des aktuellen Abrufs (es läuft immer nur einer)

    /// <summary>Merkt Mails zum Zurückholen aus dem Papierkorb vor und startet den Abruf (oder hängt ihn an den laufenden an).</summary>
    public static void Zurueckholen(IEnumerable<long> mailIds) => Vormerken(mailIds, s_zurueck, s_wegwerfen, s_loeschen);
    /// <summary>Merkt Mails vor, die sofort in den Multinado-Papierkorb sollen.</summary>
    public static void InPapierkorb(IEnumerable<long> mailIds) => Vormerken(mailIds, s_wegwerfen, s_zurueck, s_loeschen);
    /// <summary>Merkt Mails im Multinado-Papierkorb zum sofortigen endgültigen Löschen vor („Papierkorb leeren“, genau die bestätigten).</summary>
    public static void EndgueltigLoeschen(IEnumerable<long> mailIds) => Vormerken(mailIds, s_loeschen, s_zurueck, s_wegwerfen);

    static void Vormerken(IEnumerable<long> ids, ConcurrentDictionary<long, long> ziel, params ConcurrentDictionary<long, long>[] andere)
    {
        var nr = Interlocked.Increment(ref s_auftragNr);
        foreach (var id in ids) { foreach (var a in andere) a.TryRemove(id, out _); ziel[id] = nr; }
        Anstossen();
    }

    /// <summary>Verwirft Aufträge, die schon beim Start des Abrufs vorlagen (Nummer bis <paramref name="grenze"/>); gibt ihre Anzahl zurück.</summary>
    static int AlteAuftraegeVerwerfen(long grenze)
    {
        var n = 0;
        foreach (var d in new[] { s_zurueck, s_wegwerfen, s_loeschen })
            foreach (var (id, nr) in d.ToArray())
                if (nr <= grenze && d.TryRemove(new KeyValuePair<long, long>(id, nr))) n++;
        return n;
    }

    static void Anstossen()
    {
        if (Laeuft) s_nochmal = true;
        else _ = StartenAsync();
    }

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
        if (Laeuft) { s_nochmal = true; return false; }
        Laeuft = true;
        s_geaendert = false;
        s_cts = new CancellationTokenSource();
        var ct = s_cts.Token;
        var abgebrochen = false;
        var grenze = Interlocked.Read(ref s_auftragNr);
        Melden("Abruf läuft …");
        try { Melden(await Task.Run(() => LaufAsync(nurKonto, ct), ct)); }
        catch (OperationCanceledException) { abgebrochen = true; Melden("Abruf angehalten. Bereits eingelesene Mails bleiben erhalten; beim nächsten Abruf geht es dort weiter."); }
        catch (Exception ex) { Absturzdienst.Ablegen(ex); Melden("Abruf abgebrochen: " + ex.Message); }
        finally
        {
            Laeuft = false;
            abgebrochen |= s_cts.IsCancellationRequested;
            s_cts.Dispose(); s_cts = null;
            // Angehalten: auch während des Abrufs erteilte Aufträge verfallen, sonst liefen sie unbemerkt beim nächsten automatischen Abruf
            if (abgebrochen) grenze = Interlocked.Read(ref s_auftragNr);
            if (AlteAuftraegeVerwerfen(grenze) is > 0 and var verworfen)
            {
                s_geaendert = true;
                Status += $" {verworfen:N0} Aufträge aus der Übersicht wurden nicht ausgeführt (Postfach nicht erreichbar, ausgeschaltet, auf „Nur Vorschau“ oder Abruf angehalten) und sind verworfen. Bitte bei Bedarf erneut auslösen.";
            }
            var geaendert = s_geaendert;
            var nochmal = s_nochmal && !abgebrochen;
            s_nochmal = false;
            Auf(() =>
            {
                StatusGeaendert?.Invoke();
                if (geaendert) BestandGeaendert?.Invoke();
                if (nochmal) _ = StartenAsync();
            });
        }
        return true;
    }

    public static void Anhalten() { s_nochmal = false; s_cts?.Cancel(); }

    static async Task<string> LaufAsync(long? nurKonto, CancellationToken ct)
    {
        var meldungen = new List<string>();
        var schritt = Math.Clamp(App.Einstellungen.Ganzzahl("abruf.anzahl_mails"), 100, 20000);
        var konten = App.Konten.Alle().Where(k => k.Aktiv && (nurKonto is null || k.Id == nurKonto)).ToList();
        if (konten.Count == 0) return "Kein eingeschaltetes Postfach. Lege unter „Postfächer“ ein Postfach an.";
        s_lauf = null;   // ein Protokoll-Lauf je Abruf, angelegt beim ersten Eintrag
        foreach (var k in konten)
        {
            ct.ThrowIfCancellationRequested();
            var pw = Passwortschutz.Lesen(k.PasswortGeschuetzt);
            if (pw is null) { meldungen.Add($"{k.Name}: kein Passwort gespeichert."); Fehler(k, "kein Passwort gespeichert"); continue; }
            try
            {
                Melden($"{k.Name}: Verbindung wird aufgebaut …");
                await using var v = await ImapVerbindung.OeffnenAsync(new ImapZugang(k.ImapServer, k.ImapPort, k.Ssl, k.Benutzer, pw), ct);
                var neu = 0;
                var entfernt = 0;
                var vorher = App.Mails.MaxId();
                AbgleichErgebnis e = new(0, 0, 0);
                async Task EinlesenAsync()
                {
                    do
                    {
                        var bisher = neu;
                        e = await Abgleich.AusfuehrenAsync(v, App.Mails, k.Id, k.PapierkorbOrdner, schritt,
                            (n, gesamt) => { if (n > 0) s_geaendert = true; Melden($"{k.Name}: {bisher + n:N0} Mails eingelesen, noch {Math.Max(0, gesamt - n):N0} offen …"); }, ct);
                        neu += e.Neu;
                        entfernt += e.Entfernt;
                        if (e.Neu > 0 || e.Entfernt > 0) { s_geaendert = true; Bestand(); }
                    } while (e.Offen > 0 && e.Neu > 0);
                }
                await EinlesenAsync();
                Melden($"{k.Name}: prüft Kennzeichen …");
                await Abgleich.AuffrischenAsync(v, App.Mails, k.Id, k.PapierkorbOrdner, ct);
                Protokollieren(k);
                // Aufräumen direkt nach dem Einlesen, solange die Verbindung frisch ist; die KI (kann dauern) danach,
                // ihre Einordnungen werden beim nächsten Abruf ausgeführt
                var aufgeraeumt = await AufraeumenAsync(v, k, ct);
                if (aufgeraeumt.Length > 0)
                {
                    var (n0, e0) = (neu, entfernt);
                    await EinlesenAsync();   // verschobene Mails im Papierkorb bzw. Posteingang neu einlesen
                    (neu, entfernt) = (n0, e0);
                    Protokollieren(k);
                }
                var ki = await KiAsync(k, ct);
                if (ki.Length > 0) Protokollieren(k);
                if (k.LetzterAbruf is { } letzter) WichtigeMelden(k, vorher, letzter);   // nach der KI: auch was sie als wichtig erkennt
                App.Konten.AbrufVermerken(k.Id, DateTimeOffset.Now);
                LetzteFehler.TryRemove(k.Id, out _);
                var stand = App.Mails.Fortschritt().GetValueOrDefault(k.Id);
                meldungen.Add($"{k.Name}: {stand.Lokal:N0} Mails im Bestand" + (neu > 0 ? $", {neu:N0} neu eingelesen" : ", nichts Neues") +
                    (entfernt > 0 ? $", {entfernt:N0} nicht mehr auf dem Server" : "") + aufgeraeumt + ki + ".");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { meldungen.Add($"{k.Name}: {ImapDienst.Fehlertext(ex)}"); Fehler(k, ImapDienst.Fehlertext(ex)); }
        }
        return $"Abruf beendet um {DateTime.Now:HH:mm} Uhr. " + string.Join(" ", meldungen);
    }

    /// <summary>Schreibt ins Protokoll nur Mails, deren Einordnung oder Ergebnis sich seit dem letzten Eintrag geändert hat.</summary>
    static void Fehler(Konto k, string text)
    {
        var neu = !LetzteFehler.TryGetValue(k.Id, out var alt) || alt != text;
        LetzteFehler[k.Id] = text;
        if (neu) Auf(() => AbrufFehler?.Invoke(k.Name, text));   // nur beim ersten Auftreten melden, nicht alle 15 Minuten
    }

    static void Protokollieren(Konto k)
    {
        if (!App.Einstellungen.Wahrheit("protokoll.aktiv")) return;
        var mails = App.Mails.Alle(k.Id);
        var auswertung = Auswertung.Erstellen(mails);
        var neu = new List<(long KontoId, MailKopf Kopf, Entscheidung E, bool Vorschau)>();
        var staende = new List<(long, string)>();
        foreach (var (m, e) in mails.Zip(auswertung))
        {
            var st = $"{e.Einordnung.Kategorie.Name}|{e.Aktion}";
            if (st == m.Protokolliert) continue;
            if (!k.Vorschau && (e.Aktion is Aktion.InPapierkorb or Aktion.Loeschen || (e.Aktion == Aktion.Markieren && !m.Papierkorb && !Ausfuehrung.Markiert(m)))) continue;   // trägt AufraeumenAsync ein, sobald es ausgeführt ist
            neu.Add((k.Id, m.Kopf, e, k.Vorschau));
            staende.Add((m.Id, st));
        }
        if (neu.Count == 0) return;
        s_lauf ??= App.Protokoll.NeuerLauf("Abruf");
        App.Protokoll.SchreibenViele(s_lauf, neu);
        App.Mails.ProtokolliertSetzen(staende);
    }

    /// <summary>Zugang zur eingestellten KI aus den Einstellungen; null, wenn keine KI eingestellt ist oder die Einwilligung fehlt.</summary>
    public static KiZugang? KiZugangLesen(bool einwilligungPruefen = true)
    {
        var text = App.Einstellungen.Text("ki.anbieter");
        var anbieter = KiZugang.AnbieterAus(text);
        if (anbieter == KiAnbieter.Keine) return null;
        if (einwilligungPruefen && ZustimmungNoetig(anbieter, App.Einstellungen.Text("ki.ollama_adresse")) && App.Einstellungen.Text("ki.einwilligung") != Einwilligung(text, App.Einstellungen.Text("ki.ollama_adresse"))) return null;
        var geheim = App.Einstellungen.Text("ki.api_schluessel");
        string schluessel = "";
        var fuer = App.Einstellungen.Text("ki.schluessel_fuer");
        if (geheim.Length > 0 && (fuer.Length == 0 || fuer == text)) { try { schluessel = Passwortschutz.Lesen(Convert.FromBase64String(geheim)) ?? ""; } catch (FormatException) { } }
        return new KiZugang(anbieter, schluessel, App.Einstellungen.Text("ki.modell"), App.Einstellungen.Text("ki.ollama_adresse"));
    }

    /// <summary>Wofür zugestimmt wurde: der Anbieter, bei Ollama zusätzlich die Adresse (eine andere Adresse braucht eine neue Zustimmung).</summary>
    public static string Einwilligung(string anbieterText, string ollamaAdresse) =>
        KiZugang.AnbieterAus(anbieterText) == KiAnbieter.Ollama ? anbieterText + "|" + KiDienst.OllamaBasis(ollamaAdresse) : anbieterText;

    /// <summary>Cloud-Anbieter immer; Ollama nur, wenn es nicht auf diesem PC läuft (dann gehen Daten über das Netz).</summary>
    public static bool ZustimmungNoetig(KiAnbieter anbieter, string ollamaAdresse) =>
        anbieter is KiAnbieter.Claude or KiAnbieter.ChatGpt or KiAnbieter.Gemini || (anbieter == KiAnbieter.Ollama && !KiDienst.IstLokal(ollamaAdresse));

    /// <summary>
    /// Lässt Mails ohne passende Regel von der KI einordnen (neueste zuerst, höchstens ki.max_je_abruf, jede nur einmal).
    /// Fehler der KI brechen nur diesen Schritt ab und erscheinen in der Statuszeile; der Abruf läuft weiter.
    /// </summary>
    static async Task<string> KiAsync(Konto k, CancellationToken ct)
    {
        if (KiZugangLesen() is not { } zugang)
            return KiZugangLesen(einwilligungPruefen: false) is null ? "" : ", KI: Zustimmung fehlt, bitte unter Einstellungen im Bereich KI einmal „Speichern“ klicken";
        var max = Math.Clamp(App.Einstellungen.Ganzzahl("ki.max_je_abruf"), 0, 5000);
        if (max == 0) return "";
        var regeln = App.Regeln.Alle();
        var kandidaten = App.Mails.Alle(k.Id).Where(m => !m.Papierkorb && !m.KiGefragt && Regelwerk.Einordnen(m.Kopf, regeln).Regel is null)
            .OrderByDescending(m => m.Kopf.Datum).Take(max).ToList();
        if (kandidaten.Count == 0) return "";
        var kategorien = App.Kategorien.Alle();
        var dienst = new KiDienst(zugang);
        var fertig = 0;
        string? letzterFehler = null;
        var kiGeht = false;   // hat die KI in diesem Lauf schon richtig geantwortet (Stapel oder Test)?
        foreach (var stapel in kandidaten.Chunk(KiDienst.Stapel))
        {
            ct.ThrowIfCancellationRequested();
            // Vor jedem Stapel erneut: wurde inzwischen „Keine KI“ oder ein anderer Anbieter gewählt, sofort aufhören
            if (KiZugangLesen() != zugang) return (fertig > 0 ? $", {fertig:N0} von der KI eingeordnet" : "") + ", KI-Einordnung beendet (Einstellungen geändert)";
            Melden($"{k.Name}: KI ordnet ein … {fertig:N0} von {kandidaten.Count:N0}");
            try
            {
                var erg = await dienst.EinordnenAsync(stapel.Select(m => new KiMail(m.Id, m.Kopf.Absender, m.Kopf.Betreff, m.Kopf.Text)).ToList(), kategorien, ct);
                if (KiZugangLesen() != zugang) return (fertig > 0 ? $", {fertig:N0} von der KI eingeordnet" : "") + ", KI-Einordnung beendet (Einstellungen geändert)";
                App.Mails.KiSetzen(erg.Select(x => (x.Key, x.Value)));
                fertig += stapel.Length;
                s_geaendert = true;
                kiGeht = true;
            }
            catch (KiFehler ex) when (ex.NurDieseAnfrage)
            {
                // Liegt es an diesem Stapel oder an der KI? Ohne bisherigen Erfolg einmal kurz testen (ohne Mails). Antwortet die KI dort,
                // lag es am Stapel: Fehlversuch zählen (ab dem dritten gilt er als gefragt) und weiter. Sonst grundsätzlich: abbrechen, nichts zählen.
                letzterFehler = ex.Message;
                if (!kiGeht)
                {
                    try { await dienst.TestenAsync(ct); kiGeht = true; }
                    catch (KiFehler) { return (fertig > 0 ? $", {fertig:N0} von der KI eingeordnet" : "") + $", KI: {ex.Message}"; }
                }
                App.Mails.KiFehlversuch(stapel.Select(m => m.Id));
            }
            catch (KiFehler ex) { return (fertig > 0 ? $", {fertig:N0} von der KI eingeordnet" : "") + $", KI: {ex.Message}"; }
        }
        return (fertig > 0 ? $", {fertig:N0} von der KI eingeordnet ({dienst.Modell})" : "") + (letzterFehler is null ? "" : $", KI teilweise fehlgeschlagen: {letzterFehler}");
    }

    /// <summary>Hinweis auf neu eingetroffene Mails, die vorgelegt werden (nicht beim ersten Einlesen und nicht für alte Mails aus dem Bestand).</summary>
    static void WichtigeMelden(Konto k, long vorherMaxId, DateTimeOffset letzterAbruf)
    {
        if (!App.Einstellungen.Wahrheit("start.hinweis_wichtig")) return;
        var neue = App.Mails.Alle(k.Id).Where(m => m.Id > vorherMaxId && !m.Papierkorb && m.Kopf.Datum >= letzterAbruf.AddDays(-1)).ToList();
        if (neue.Count == 0) return;
        var wichtig = neue.Zip(Auswertung.Erstellen(neue)).Where(x => x.Second.Aktion == Aktion.Vorlegen).Select(x => x.First.Kopf).ToList();
        if (wichtig.Count > 0) Auf(() => NeueWichtige?.Invoke(wichtig));
    }

    /// <summary>
    /// Führt bei Postfächern, die nicht auf „Nur Vorschau“ stehen, die Ergebnisse aus: Aufzuräumendes in den Multinado-Papierkorb,
    /// abgelaufene Mails dort endgültig löschen, dazu die Aufträge aus der Übersicht (zurückholen, wegwerfen, Papierkorb leeren).
    /// Bei „Nur Vorschau“ werden Aufträge für dieses Postfach verworfen; auf dem Server ändert sich nichts.
    /// </summary>
    static async Task<string> AufraeumenAsync(IPostfachVerbindung v, Konto k, CancellationToken ct)
    {
        // Stand jetzt, nicht vom Beginn des Abrufs: wurde inzwischen „Nur Vorschau“ eingeschaltet oder das Postfach ausgeschaltet, nichts tun
        bool Darf() => App.Konten.Alle().FirstOrDefault(x => x.Id == k.Id) is { Aktiv: true, Vorschau: false };
        var mails = App.Mails.Alle(k.Id);
        var eigene = mails.Select(m => m.Id).ToHashSet();
        var zurueckIds = s_zurueck.Keys.Where(eigene.Contains).ToHashSet();
        var wegIds = s_wegwerfen.Keys.Where(eigene.Contains).ToHashSet();
        var loeschIds = s_loeschen.Keys.Where(eigene.Contains).ToHashSet();
        if (!Darf()) return "";   // Aufträge verfallen am Ende des Abrufs mit Meldung
        void Erledigt()
        {
            foreach (var id in zurueckIds) s_zurueck.TryRemove(id, out _);
            foreach (var id in wegIds) s_wegwerfen.TryRemove(id, out _);
            foreach (var id in loeschIds) s_loeschen.TryRemove(id, out _);
        }
        var paare = mails.Zip(Auswertung.Erstellen(mails)).ToList();
        var weg = paare.Where(p => !p.First.Papierkorb && !zurueckIds.Contains(p.First.Id) && (p.Second.Aktion == Aktion.InPapierkorb || wegIds.Contains(p.First.Id))).ToList();
        var loeschen = paare.Where(p => p.First.Papierkorb && !zurueckIds.Contains(p.First.Id) && (p.Second.Aktion == Aktion.Loeschen
            || (loeschIds.Contains(p.First.Id) && p.Second.Einordnung.Kategorie.Behandlung != Behandlung.Schuetzen))).ToList();   // geschützte nie, auch nicht beim Leeren
        var zurueck = paare.Where(p => p.First.Papierkorb && zurueckIds.Contains(p.First.Id)).ToList();
        var markieren = paare.Where(p => !p.First.Papierkorb && p.Second.Aktion == Aktion.Markieren && !Ausfuehrung.Markiert(p.First) && !wegIds.Contains(p.First.Id)).ToList();
        if (weg.Count + loeschen.Count + zurueck.Count + markieren.Count == 0) { Erledigt(); return ""; }
        Melden($"{k.Name}: räumt auf …");
        var entscheidung = paare.ToDictionary(p => p.First.Id, p => p.Second);
        var protokoll = App.Einstellungen.Wahrheit("protokoll.aktiv");
        // Jedes erledigte Paket sofort protokollieren: auch bei Abbruch mitten im Aufräumen bleibt nachvollziehbar, was geschehen ist
        void Paket(Aktion a, IReadOnlyList<GespeicherteMail> fertig)
        {
            s_geaendert = true;
            if (a != Aktion.Markieren)   // Markieren erledigt keinen Auftrag aus der Übersicht
                foreach (var m in fertig) { s_zurueck.TryRemove(m.Id, out _); s_wegwerfen.TryRemove(m.Id, out _); s_loeschen.TryRemove(m.Id, out _); }
            if (!protokoll) return;
            s_lauf ??= App.Protokoll.NeuerLauf("Abruf");
            App.Protokoll.SchreibenViele(s_lauf, fertig.Select(m => (k.Id, m.Kopf,
                a == Aktion.Zurueckgeholt ? new Entscheidung(a, entscheidung[m.Id].Einordnung, null) : entscheidung[m.Id] with { Aktion = a }, false)));
            if (a == Aktion.Markieren) App.Mails.ProtokolliertSetzen(fertig.Select(m => (m.Id, $"{entscheidung[m.Id].Einordnung.Kategorie.Name}|{a}")).ToList());
        }
        AusfuehrErgebnis r;
        try
        {
            r = await Ausfuehrung.AusfuehrenAsync(v, App.Mails, k.Id, k.PapierkorbOrdner,
                weg.Select(p => p.First).ToList(), loeschen.Select(p => p.First).ToList(), zurueck.Select(p => p.First).ToList(), ct, Darf, Paket,
                markieren.Select(p => p.First).ToList());
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return ", Aufräumen abgebrochen, weil das Postfach inzwischen auf „Nur Vorschau“ steht oder ausgeschaltet ist";
        }
        Erledigt();
        s_geaendert = true;
        var teile = new List<string>();
        if (r.Verschoben > 0) teile.Add($"{r.Verschoben:N0} in den Papierkorb verschoben");
        if (r.Geloescht > 0) teile.Add($"{r.Geloescht:N0} endgültig gelöscht");
        if (r.Zurueck > 0) teile.Add($"{r.Zurueck:N0} zurückgeholt");
        if (r.MarkiertIds.Count > 0) teile.Add($"{r.MarkiertIds.Count:N0} als „{Ausfuehrung.Kennzeichen}“ gekennzeichnet");
        if (r.MarkierFehler is not null) teile.Add($"Kennzeichnen abgelehnt vom Server: {r.MarkierFehler}");
        var nicht = weg.Count + loeschen.Count + zurueck.Count - r.Verschoben - r.Geloescht - r.Zurueck;
        if (nicht > 0) teile.Add($"{nicht:N0} übersprungen (der Server hat den Ordner neu nummeriert, oder die Mail trägt bei Gmail noch ein weiteres Label, z. B. Posteingang)");
        return teile.Count == 0 ? "" : ", " + string.Join(", ", teile);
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
        // Ist die KI abgeschaltet, räumen ihre gespeicherten Einordnungen auch nicht mehr auf (nur noch Vorschlag)
        var kiAufraeumen = App.Einstellungen.Wahrheit("ki.darf_aufraeumen") && KiZugang.AnbieterAus(App.Einstellungen.Text("ki.anbieter")) != KiAnbieter.Keine;
        var jetzt = DateTimeOffset.Now;
        return mails.Select(m => Bewertung.Entscheiden(m, regeln, kategorien, jetzt, tage, kiAufraeumen)).ToList();
    }
}
