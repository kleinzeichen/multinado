using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Multinado.Data;
using Multinado.Domain;
using Multinado.Mail;

namespace Multinado.App.Views;

/// <summary>Eine Zeile im Ergebnis des Probelaufs. Kopf, Ordner und UID werden für Ansicht und Korrektur gebraucht.</summary>
public sealed record VorschauZeile(long KontoId, string Postfach, string Ordner, uint Uid, MailKopf Kopf, string Einordnung, string Ergebnis, string Regel)
{
    public string Datum => Kopf.Datum.LocalDateTime.ToString("dd.MM.yyyy HH:mm");
    public string Absender => Kopf.Absender;
    public string Betreff => Kopf.Betreff;
}

/// <summary>
/// Startseite: Probelauf über alle (oder ein einzelnes) Postfach, ohne auf dem Server etwas zu verändern.
/// Ergebnis und Abrufstand sind statisch, damit sie beim Seitenwechsel erhalten bleiben; geleert wird nur bei einem neuen Probelauf.
/// </summary>
public sealed class UebersichtView : UserControl
{
    static List<VorschauZeile> s_zeilen = [];
    static readonly Dictionary<long, AbrufStand> s_staende = [];
    static long? s_nurKonto;
    static string s_status = "";
    static bool s_laeuft;
    static event Action? s_geaendert;

    readonly TextBlock _status = UiHelfer.Hinweis("");
    readonly DataGrid _tabelle = new() { MinHeight = 200 };
    readonly ComboBox _filter = UiHelfer.Auswahl(["Alle Mails", "Nur Wichtiges", "Nur Papierkorb-Kandidaten"], "Alle Mails");
    readonly Button _start, _weitere;

    public UebersichtView()
    {
        var oben = new StackPanel();
        oben.Children.Add(UiHelfer.Titel("Übersicht"));
        var konten = App.Konten.Alle().Count(k => k.Aktiv);
        var anzahl = Anzahl();
        oben.Children.Add(UiHelfer.Hinweis(konten == 0
            ? "Noch kein Postfach eingerichtet. Lege unter „Postfächer“ dein erstes E-Mail-Konto an. Danach zeigt dir der Probelauf hier, wie Multinado deine Mails einordnen würde."
            : $"{konten} aktive(s) Postfach/Postfächer. Der Probelauf liest je Postfach die neuesten {anzahl} Mails (Posteingang und Spam-Ordner zusammen) und zeigt, was Multinado damit tun würde. Auf dem Mailserver wird dabei nichts verändert. Doppelklick zeigt eine Mail, Rechtsklick korrigiert die Einordnung."));
        _start = UiHelfer.Knopf("Probelauf starten", async (_, _) => await ProbelaufAsync(null));
        _start.IsEnabled = konten > 0;
        _weitere = UiHelfer.Knopf($"Weitere {anzahl} Mails laden", async (_, _) => await WeitereAsync(), true);
        _weitere.ToolTip = "Holt je Postfach die nächsten älteren Mails dazu. Die bisherige Liste bleibt stehen.";
        _filter.SelectionChanged += (_, _) => Filtern();
        _filter.ToolTip = "Blendet in der Tabelle nur einen Teil der Mails ein.";
        oben.Children.Add(UiHelfer.Leiste(_start, _weitere, UiHelfer.Knopf("Postfächer …", (_, _) => (App.Hauptfenster as MainWindow)?.Anzeigen("Postfächer"), true), _filter));
        oben.Children.Add(_status);

        foreach (var (kopf, feld, breite) in new[] { ("Postfach", "Postfach", 110.0), ("Datum", "Datum", 120.0), ("Absender", "Absender", 200.0), ("Betreff", "Betreff", 280.0), ("Einordnung", "Einordnung", 120.0), ("Ergebnis", "Ergebnis", 170.0), ("Regel", "Regel", 200.0) })
            _tabelle.Columns.Add(new DataGridTextColumn { Header = kopf, Binding = new Binding(feld), Width = new DataGridLength(breite, DataGridLengthUnitType.Star), MinWidth = 60 });
        _tabelle.MouseDoubleClick += async (_, e) =>
        {
            if (e.OriginalSource is FrameworkElement { DataContext: VorschauZeile z }) await AnsehenAsync(z);
        };
        _tabelle.ContextMenu = new ContextMenu();   // ohne vorhandenes Menü löst WPF das Öffnen-Ereignis nicht aus
        _tabelle.ContextMenuOpening += (_, e) =>
        {
            if (e.OriginalSource is FrameworkElement { DataContext: VorschauZeile z }) { _tabelle.SelectedItem = z; _tabelle.ContextMenu = Menue(z); }
            else e.Handled = true;
        };

        var d = new DockPanel();
        DockPanel.SetDock(oben, Dock.Top);
        d.Children.Add(oben); d.Children.Add(_tabelle);
        Content = d;
        Action aktualisieren = Anzeigen;
        Loaded += (_, _) => { s_geaendert += aktualisieren; Anzeigen(); };
        Unloaded += (_, _) => s_geaendert -= aktualisieren;
        Anzeigen();
    }

    static int Anzahl() => Math.Clamp(App.Einstellungen.Ganzzahl("abruf.anzahl_mails"), 1, 2000);

    void Anzeigen()
    {
        Filtern();
        _status.Text = s_status;
        _start.IsEnabled = !s_laeuft && App.Konten.Alle().Any(k => k.Aktiv);
        var aktive = App.Konten.Alle().Where(k => k.Aktiv).Select(k => k.Id).ToHashSet();
        _weitere.IsEnabled = !s_laeuft && s_staende.Any(s => s.Value.Rest > 0 && aktive.Contains(s.Key));
        _weitere.Visibility = s_staende.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void Filtern()
    {
        _tabelle.ItemsSource = (_filter.SelectedItem as string) switch
        {
            "Nur Wichtiges" => s_zeilen.Where(z => z.Ergebnis == Klartext.Aktionen[Aktion.Vorlegen]).ToList(),
            "Nur Papierkorb-Kandidaten" => s_zeilen.Where(z => z.Ergebnis.StartsWith(Klartext.Aktionen[Aktion.InPapierkorb], StringComparison.Ordinal) || z.Ergebnis.StartsWith("Papierkorb ab", StringComparison.Ordinal)).ToList(),
            _ => s_zeilen,
        };
    }

    /// <summary>Neuer Probelauf: leert die Liste. <paramref name="nurKonto"/> = nur dieses Postfach (Einzelabruf).</summary>
    public async Task ProbelaufAsync(long? nurKonto)
    {
        if (s_laeuft) { UiHelfer.Info("Es läuft bereits ein Abruf. Bitte warte, bis er fertig ist, und starte dann erneut."); return; }
        s_zeilen = [];
        s_staende.Clear();
        s_nurKonto = nurKonto;
        await AbrufenAsync("Probelauf läuft …");
    }

    static async Task WeitereAsync()
    {
        if (s_laeuft || s_staende.Count == 0) return;
        await AbrufenAsync("Weitere Mails werden geladen …");
    }

    /// <summary>Läuft unabhängig von der gerade gezeigten Seite weiter; jede sichtbare Übersicht wird danach aktualisiert.</summary>
    static async Task AbrufenAsync(string meldung)
    {
        s_laeuft = true;
        s_status = meldung;
        s_geaendert?.Invoke();
        try { s_status = await AusfuehrenAsync(); }
        catch (Exception ex) { s_status = "Abruf abgebrochen: " + ex.Message; }
        finally { s_laeuft = false; s_geaendert?.Invoke(); }
    }

    static async Task<string> AusfuehrenAsync()
    {
        var meldungen = new List<string>();
        var regeln = App.Regeln.Alle();
        var frist = App.Einstellungen.Ganzzahl("fristen.newsletter_tage");
        var anzahl = Anzahl();
        var jetzt = DateTimeOffset.Now;
        var protokollieren = App.Einstellungen.Wahrheit("protokoll.aktiv");
        long? lauf = protokollieren ? App.Protokoll.NeuerLauf(s_staende.Count == 0 ? "Probelauf" : "Probelauf (weitere)") : null;
        var neu = new List<VorschauZeile>();
        foreach (var k in App.Konten.Alle().Where(k => k.Aktiv && (s_nurKonto is null || k.Id == s_nurKonto)))
        {
            if (s_staende.TryGetValue(k.Id, out var alt) && alt.Rest == 0) continue;
            var pw = Passwortschutz.Lesen(k.PasswortGeschuetzt);
            if (pw is null) { meldungen.Add($"{k.Name}: kein Passwort gespeichert."); continue; }
            var stand = s_staende.TryGetValue(k.Id, out var st) ? st : s_staende[k.Id] = new AbrufStand();
            try
            {
                var mails = await ImapDienst.LesenAsync(new ImapZugang(k.ImapServer, k.ImapPort, k.Ssl, k.Benutzer, pw), anzahl, stand);
                foreach (var m in mails)
                {
                    var e = Regelwerk.Entscheiden(m.Kopf, regeln, jetzt, frist);
                    if (protokollieren) App.Protokoll.Schreiben(lauf, k.Id, m.Kopf, e, vorschau: true);
                    neu.Add(Zeile(k.Id, k.Name, m.Ordner, m.Uid, m.Kopf, e));
                }
                var spam = mails.Count(m => m.Kopf.ImSpamOrdner);
                meldungen.Add($"{k.Name}: {mails.Count} Mails angesehen{(spam > 0 ? $", davon {spam} aus dem Spam-Ordner" : "")}; {Math.Max(0, stand.Rest)} ältere noch nicht geladen.");
            }
            catch (Exception ex) { meldungen.Add($"{k.Name}: {ex.Message}"); }
        }
        s_zeilen = [.. s_zeilen, .. neu];
        Bewerten();   // Korrekturen, die während des Abrufs gespeichert wurden, gelten auch für die neuen Zeilen
        var wichtig = s_zeilen.Count(z => z.Ergebnis == Klartext.Aktionen[Aktion.Vorlegen]);
        var weg = s_zeilen.Count(z => z.Ergebnis == Klartext.Aktionen[Aktion.InPapierkorb]);
        return string.Join("\n", meldungen) + $"\nInsgesamt {s_zeilen.Count} Mails in der Liste: {wichtig} wichtig, {weg} würden jetzt in den Papierkorb verschoben. Es wurde nichts verändert.";
    }

    static VorschauZeile Zeile(long kontoId, string postfach, string ordner, uint uid, MailKopf kopf, Entscheidung e)
    {
        var ergebnis = e.Aktion == Aktion.Abwarten && e.FaelligAm is { } f ? $"Papierkorb ab {f:dd.MM.yyyy}" : Klartext.Aktionen[e.Aktion];
        var einordnung = e.Einordnung.Kategorie == Kategorie.Normal ? "Normal" : Klartext.Kategorien[e.Einordnung.Kategorie].Split(" – ")[0];
        return new VorschauZeile(kontoId, postfach, ordner, uid, kopf, einordnung, ergebnis, e.Einordnung.Regel?.Name ?? "");
    }

    /// <summary>Nach einer Korrektur alle Zeilen mit den aktuellen Regeln neu bewerten (ohne neuen Abruf).</summary>
    void NeuBewerten()
    {
        Bewerten();
        Filtern();
    }

    static void Bewerten()
    {
        var regeln = App.Regeln.Alle();
        var frist = App.Einstellungen.Ganzzahl("fristen.newsletter_tage");
        var jetzt = DateTimeOffset.Now;
        s_zeilen = s_zeilen.Select(z => Zeile(z.KontoId, z.Postfach, z.Ordner, z.Uid, z.Kopf, Regelwerk.Entscheiden(z.Kopf, regeln, jetzt, frist))).ToList();
    }

    ContextMenu Menue(VorschauZeile z)
    {
        var menue = new ContextMenu();
        var ansehen = new MenuItem { Header = "Mail ansehen", FontWeight = FontWeights.SemiBold };
        ansehen.Click += async (_, _) => await AnsehenAsync(z);
        menue.Items.Add(ansehen);
        menue.Items.Add(new Separator());
        if (z.Kopf.Absender.Length > 0)
            menue.Items.Add(Untermenue($"Absender {MailAnsicht.Maskiert(z.Kopf.Absender)} künftig als", k => Korrigieren(new Bedingung(Feld.Absender, Vergleich.Gleich, [z.Kopf.Absender]), $"Absender {z.Kopf.Absender}", k)));
        // Keine Domain-Regel für Freemail-Anbieter: sie träfe alle Absender dort, nicht nur diesen
        if (z.Kopf.AbsenderDomain.Length > 0 && !MailAnsicht.Freemail.Contains(z.Kopf.AbsenderDomain))
            menue.Items.Add(Untermenue($"Domain {MailAnsicht.Maskiert(z.Kopf.AbsenderDomain)} künftig als", k => Korrigieren(new Bedingung(Feld.AbsenderDomain, Vergleich.EndetMit, [z.Kopf.AbsenderDomain]), $"Domain {z.Kopf.AbsenderDomain}", k)));
        return menue;
    }

    static MenuItem Untermenue(string titel, Action<Kategorie> aktion)
    {
        var m = new MenuItem { Header = titel };
        foreach (var (k, text) in Klartext.Kategorien.Where(x => x.Key != Kategorie.Normal))
        {
            var kat = k;
            var eintrag = new MenuItem { Header = text };
            eintrag.Click += (_, _) => aktion(kat);
            m.Items.Add(eintrag);
        }
        return m;
    }

    /// <summary>
    /// Legt eine Regel ganz oben an (direkt hinter den Schutzregeln) oder ändert eine vorhandene Regel mit genau dieser Bedingung.
    /// So „lernt“ Multinado aus Korrekturen, ohne Daten weiterzugeben.
    /// </summary>
    void Korrigieren(Bedingung b, string beschreibung, Kategorie kategorie)
    {
        var regeln = App.Regeln.Alle();
        var vorhanden = regeln.FirstOrDefault(r => r.Bedingungen.Count == 1 && r.Bedingungen[0].Feld == b.Feld && r.Bedingungen[0].Vergleich == b.Vergleich
            && r.Bedingungen[0].Werte.Count == 1 && string.Equals(r.Bedingungen[0].Werte[0], b.Werte[0], StringComparison.OrdinalIgnoreCase));
        var name = $"{beschreibung}: {Klartext.Kategorien[kategorie].Split(" – ")[0]}";
        var id = App.Regeln.Speichern(vorhanden is not null ? vorhanden with { Name = name, Kategorie = kategorie, Aktiv = true } : new Regel(0, name, [b], kategorie));
        App.Regeln.HinterSchutzregelnEinreihen(id);
        NeuBewerten();
        s_status = $"Regel „{name}“ gespeichert und oben in die Regelliste eingefügt (direkt hinter den Schutzregeln). Die Liste wurde neu bewertet.";
        _status.Text = s_status;
    }

    static bool s_oeffnet;

    static async Task AnsehenAsync(VorschauZeile z)
    {
        if (s_oeffnet) return;   // mehrfacher Doppelklick öffnet nicht mehrere Fenster
        s_oeffnet = true;
        var cursor = System.Windows.Input.Mouse.OverrideCursor;
        System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
        try { await AnsehenInternAsync(z); }
        finally { s_oeffnet = false; System.Windows.Input.Mouse.OverrideCursor = cursor; }
    }

    static async Task AnsehenInternAsync(VorschauZeile z)
    {
        var k = App.Konten.Alle().FirstOrDefault(x => x.Id == z.KontoId);
        var pw = k is null ? null : Passwortschutz.Lesen(k.PasswortGeschuetzt);
        if (k is null || pw is null) { UiHelfer.Fehler("Das Postfach dieser Mail ist nicht mehr eingerichtet oder hat kein Passwort."); return; }
        MailInhalt inhalt;
        try { inhalt = await ImapDienst.InhaltLesenAsync(new ImapZugang(k.ImapServer, k.ImapPort, k.Ssl, k.Benutzer, pw), z.Ordner, z.Uid); }
        catch (Exception ex) { UiHelfer.Fehler("Die Mail konnte nicht geladen werden: " + ex.Message); return; }
        MailAnsicht.Zeigen(inhalt, z.Einordnung, z.Regel);
    }
}
