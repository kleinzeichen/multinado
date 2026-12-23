using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using Multinado.Data;
using Multinado.Domain;
using Multinado.Mail;

namespace Multinado.App.Views;

/// <summary>Eine Zeile der Übersicht: Mail aus dem lokalen Bestand plus Entscheidung nach den aktuellen Regeln.</summary>
public sealed class MailZeile(GespeicherteMail m, string postfach, Entscheidung e)
{
    public GespeicherteMail M { get; } = m;
    public Entscheidung E { get; } = e;
    public string Postfach { get; } = postfach;
    public DateTimeOffset DatumWert => M.Kopf.Datum;
    public string Datum => M.Kopf.Datum.LocalDateTime.ToString("dd.MM.yyyy HH:mm");
    public string Absender => M.Kopf.Absender;
    public string Betreff => M.Kopf.Betreff;
    public string Einordnung => E.Einordnung.Kategorie.Id == 0 ? "" : E.Einordnung.Kategorie.Name + (E.Einordnung.DurchKi ? " (KI)" : "");
    public string Regel => E.Einordnung.Regel?.Name ?? (E.Einordnung.DurchKi ? "Vorschlag der KI" : "");
    public string Ergebnis => E.Aktion switch
    {
        Aktion.Abwarten when E.FaelligAm is { } f => $"Papierkorb ab {f.LocalDateTime:dd.MM.yyyy}",
        Aktion.ImPapierkorb when E.Einordnung.Kategorie.Behandlung == Behandlung.Schuetzen => "im Papierkorb, geschützt (wird nicht gelöscht)",
        Aktion.ImPapierkorb when E.FaelligAm is { } f => $"im Papierkorb, gelöscht ab {f.LocalDateTime:dd.MM.yyyy}",
        Aktion.Vorlegen when M.Erledigt => "erledigt",
        Aktion.Behalten when E.Einordnung.VomNutzerZurueck => "bleibt (von dir zurückgeholt)",
        Aktion.Behalten when E.Einordnung.DurchKi && E.Einordnung.Kategorie.Behandlung is Behandlung.Sofort or Behandlung.NachFrist => "bleibt (KI-Vorschlag: aufräumen)",
        Aktion.Behalten when E.Einordnung.DurchKi && E.Einordnung.Kategorie.Behandlung == Behandlung.Markieren => "bleibt (KI-Vorschlag: markieren)",
        _ => Klartext.Aktionen[E.Aktion],
    };
    public bool OffenWichtig => E.Aktion == Aktion.Vorlegen && !M.Erledigt;
}

/// <summary>
/// Startseite: der ganze eingelesene Bestand aller Postfächer mit der Einordnung nach den aktuellen Regeln.
/// Kacheln oben filtern nach Einordnung, Suche und Postfach-Auswahl grenzen weiter ein. Das Einlesen läuft im Hintergrund weiter.
/// </summary>
public sealed class UebersichtView : UserControl
{
    const string Alle = "Alle Postfächer";
    readonly TextBlock _status = UiHelfer.Hinweis("");
    readonly TextBlock _bestand = UiHelfer.Hinweis("");
    readonly DataGrid _tabelle = new() { MinHeight = 200, EnableRowVirtualization = true, EnableColumnVirtualization = true };
    readonly ComboBox _postfach;
    readonly TextBox _suche = new() { MinWidth = 240, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
    readonly WrapPanel _kacheln = new() { Margin = new Thickness(0, 6, 0, 6) };
    readonly Button _abrufen;
    readonly Button _leeren;
    readonly DispatcherTimer _suchTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    List<MailZeile> _zeilen = [];
    string _filter = "alle";
    bool _laedt, _nochmal;

    public UebersichtView()
    {
        var oben = new StackPanel();
        oben.Children.Add(UiHelfer.Titel("Übersicht"));
        var konten = App.Konten.Alle();
        oben.Children.Add(UiHelfer.Hinweis(konten.Count == 0
            ? "Noch kein Postfach eingerichtet. Lege unter „Postfächer“ dein erstes E-Mail-Konto an. Danach liest Multinado den Bestand ein und zeigt dir hier, wie es deine Mails einordnet."
            : "Hier siehst du alle eingelesenen Mails und wie Multinado sie nach deinen Regeln einordnet. Die Kacheln filtern nach Einordnung. Doppelklick zeigt eine Mail, Rechtsklick korrigiert die Einordnung."));
        _abrufen = UiHelfer.Knopf("Jetzt abrufen", async (_, _) =>
        {
            if (Abrufdienst.Laeuft) Abrufdienst.Anhalten();
            else await Abrufdienst.StartenAsync();
        });
        _leeren = UiHelfer.Knopf("Papierkorb leeren …", (_, _) => PapierkorbLeeren(), sekundaer: true);
        _leeren.ToolTip = "Löscht alle Mails im Multinado-Papierkorb der Postfächer, die aufräumen, sofort endgültig vom Mailserver (geschützte ausgenommen).";
        _postfach = UiHelfer.Auswahl([Alle, .. konten.Select(k => k.Name)], Alle);
        _postfach.SelectionChanged += (_, _) => Filtern();
        _postfach.ToolTip = "Nur die Mails eines Postfachs zeigen.";
        _suche.ToolTip = "Sucht in Absender und Betreff (Groß-/Kleinschreibung egal).";
        _suche.TextChanged += (_, _) => { _suchTimer.Stop(); _suchTimer.Start(); };
        _suchTimer.Tick += (_, _) => { _suchTimer.Stop(); Filtern(); };
        var suchText = new TextBlock { Text = "Suchen:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 6, 0) };
        oben.Children.Add(UiHelfer.Leiste(_abrufen, suchText, _suche, _postfach, _leeren));
        oben.Children.Add(_kacheln);
        oben.Children.Add(_status);
        oben.Children.Add(_bestand);

        foreach (var (kopf, feld, breite, sort) in new[] { ("Postfach", "Postfach", 100.0, "Postfach"), ("Datum", "Datum", 120.0, "DatumWert"), ("Absender", "Absender", 200.0, "Absender"),
                     ("Betreff", "Betreff", 300.0, "Betreff"), ("Einordnung", "Einordnung", 120.0, "Einordnung"), ("Ergebnis", "Ergebnis", 170.0, "Ergebnis"), ("Regel", "Regel", 180.0, "Regel") })
            _tabelle.Columns.Add(new DataGridTextColumn { Header = kopf, Binding = new Binding(feld), SortMemberPath = sort, Width = new DataGridLength(breite, DataGridLengthUnitType.Star), MinWidth = 60 });
        VirtualizingPanel.SetVirtualizationMode(_tabelle, VirtualizationMode.Recycling);
        _tabelle.MouseDoubleClick += async (_, e) =>
        {
            if (e.OriginalSource is FrameworkElement { DataContext: MailZeile z }) await AnsehenAsync(z);
        };
        _tabelle.ContextMenu = new ContextMenu();   // ohne vorhandenes Menü löst WPF das Öffnen-Ereignis nicht aus
        _tabelle.ContextMenuOpening += (_, e) =>
        {
            if (e.OriginalSource is FrameworkElement { DataContext: MailZeile z })
            {
                if (!_tabelle.SelectedItems.Contains(z)) _tabelle.SelectedItem = z;   // Mehrfachauswahl bleibt, wenn in sie geklickt wird
                _tabelle.ContextMenu = Menue(z);
            }
            else e.Handled = true;
        };

        var d = new DockPanel();
        DockPanel.SetDock(oben, Dock.Top);
        d.Children.Add(oben); d.Children.Add(_tabelle);
        Content = d;
        Action status = StatusZeigen, bestand = () => _ = LadenAsync();
        Loaded += (_, _) => { Abrufdienst.StatusGeaendert += status; Abrufdienst.BestandGeaendert += bestand; StatusZeigen(); _ = LadenAsync(); };
        Unloaded += (_, _) => { Abrufdienst.StatusGeaendert -= status; Abrufdienst.BestandGeaendert -= bestand; };
    }

    void StatusZeigen()
    {
        _abrufen.Content = Abrufdienst.Laeuft ? "Abruf anhalten" : "Jetzt abrufen";
        _abrufen.ToolTip = Abrufdienst.Laeuft ? "Hält das Einlesen an. Eingelesenes bleibt erhalten." : "Liest neue Mails aller eingeschalteten Postfächer ein. Das geschieht auch automatisch im eingestellten Abstand.";
        _abrufen.IsEnabled = Abrufdienst.Laeuft || App.Konten.Alle().Any(k => k.Aktiv);
        _status.Text = Abrufdienst.Status;
    }

    /// <summary>Lädt Bestand und Bewertung im Hintergrund (bei 10 000+ Mails spürbar) und zeigt sie dann an.</summary>
    async Task LadenAsync()
    {
        if (_laedt) { _nochmal = true; return; }
        _laedt = true;
        try
        {
            do
            {
                _nochmal = false;
                var alleKonten = App.Konten.Alle();
                var namen = alleKonten.ToDictionary(k => k.Id, k => k.Name);
                _raeumt = alleKonten.Where(k => k.Aktiv && !k.Vorschau).Select(k => k.Id).ToHashSet();
                _zeilen = await Task.Run(() =>
                {
                    var mails = App.Mails.Alle();
                    var ent = Auswertung.Erstellen(mails);
                    return mails.Zip(ent, (m, e) => new MailZeile(m, namen.GetValueOrDefault(m.KontoId) ?? "?", e)).ToList();
                });
                var fortschritt = App.Mails.Fortschritt();
                var lokal = fortschritt.Values.Sum(x => x.Lokal);
                var server = fortschritt.Values.Sum(x => x.Server);
                _bestand.Text = server == 0 ? "" : lokal >= server
                    ? $"Bestand: {lokal:N0} Mails eingelesen (vollständig)."
                    : $"Bestand: {lokal:N0} von {server:N0} Mails eingelesen. Der Rest folgt automatisch, die neuesten Mails zuerst.";
                Kacheln();
                Filtern(positionHalten: true);
                _leeren.IsEnabled = _zeilen.Any(z => z.M.Papierkorb && Raeumt(z));
            } while (_nochmal);
        }
        catch (Exception ex) { _status.Text = "Die Liste konnte nicht geladen werden: " + ex.Message; }
        finally { _laedt = false; }
    }

    /// <summary>Kacheln; der Schlüssel ist unabhängig vom Namen (eine Einordnung darf auch „Alle“ heißen).</summary>
    IEnumerable<(string Schluessel, string Name, Func<MailZeile, bool> Passt, string Hilfe)> Filter()
    {
        yield return ("alle", "Alle", _ => true, "Alle eingelesenen Mails.");
        yield return ("wichtig", "Wichtig offen", z => z.OffenWichtig, "Mails, die dir vorgelegt werden und die du noch nicht als erledigt markiert hast.");
        foreach (var k in _kategorien)
        {
            var id = k.Id;
            yield return ($"k{id}", k.Name, z => z.E.Einordnung.Kategorie.Id == id && !z.M.Papierkorb, k.Anzeige);
        }
        yield return ("ohne", "Ohne Einordnung", z => z.E.Einordnung.Kategorie.Id == 0 && !z.M.Papierkorb, "Mails, auf die keine Regel passt. Hier lohnt es sich, per Rechtsklick Regeln anzulegen.");
        yield return ("weg", "Wird aufgeräumt", z => z.E.Aktion == Aktion.InPapierkorb, "Mails, die nach deinen Regeln in den Multinado-Papierkorb gehören. Bei Postfächern, die aufräumen, verschiebt Multinado sie beim nächsten Abruf; bei „Nur Vorschau“ bleiben sie, wo sie sind.");
        yield return ("korb", "Im Papierkorb", z => z.M.Papierkorb, "Mails im Multinado-Papierkorb auf dem Server.");
    }

    List<Kategorie> _kategorien = [];

    void Kacheln()
    {
        _kategorien = App.Kategorien.Alle();
        _kacheln.Children.Clear();
        foreach (var (schluessel, name, passt, hilfe) in Filter())
        {
            var n = _zeilen.Count(passt);
            var b = UiHelfer.Knopf($"{MailAnsicht.Maskiert(name)}  {n:N0}", (_, _) => { _filter = schluessel; Kacheln(); Filtern(); }, sekundaer: schluessel != _filter);
            b.ToolTip = hilfe;
            b.Margin = new Thickness(0, 0, 6, 6);
            _kacheln.Children.Add(b);
        }
    }

    /// <summary>Wendet Kachel, Suche und Postfach an. <paramref name="positionHalten"/>: Sortierung und Scrollstand bleiben (Aktualisierung im Hintergrund).</summary>
    void Filtern(bool positionHalten = false)
    {
        var passt = Filter().FirstOrDefault(f => f.Schluessel == _filter).Passt ?? (_ => true);
        var konto = _postfach.SelectedItem as string ?? Alle;
        var suche = _suche.Text.Trim();
        var gewaehlt = _tabelle.SelectedItems.OfType<MailZeile>().Select(z => z.M.Id).ToHashSet();
        var liste = _zeilen.Where(z => passt(z) && (konto == Alle || z.Postfach == konto)
            && (suche.Length == 0 || z.Absender.Contains(suche, StringComparison.OrdinalIgnoreCase) || z.Betreff.Contains(suche, StringComparison.OrdinalIgnoreCase))).ToList();
        var sortierung = _tabelle.Items.SortDescriptions.ToList();
        var richtung = _tabelle.Columns.Select(c => c.SortDirection).ToList();
        var rolle = UiHelfer.Kind<ScrollViewer>(_tabelle);
        var offset = rolle?.VerticalOffset ?? 0;
        _tabelle.ItemsSource = liste;
        foreach (var sd in sortierung) _tabelle.Items.SortDescriptions.Add(sd);
        for (var i = 0; i < richtung.Count; i++) _tabelle.Columns[i].SortDirection = richtung[i];
        // Mehrfachauswahl über die Aktualisierung hinweg erhalten
        foreach (var w in liste.Where(z => gewaehlt.Contains(z.M.Id))) _tabelle.SelectedItems.Add(w);
        if (positionHalten) rolle?.ScrollToVerticalOffset(offset);
        else rolle?.ScrollToTop();
        if (_zeilen.Count == 0 && App.Konten.Alle().Any(k => k.Aktiv) && !Abrufdienst.Laeuft && Abrufdienst.Status.Length == 0)
            _status.Text = "Noch keine Mails eingelesen. Klicke auf „Jetzt abrufen“.";
    }

    ContextMenu Menue(MailZeile z)
    {
        var menue = new ContextMenu();
        var ansehen = new MenuItem { Header = "Mail ansehen", FontWeight = FontWeights.SemiBold };
        ansehen.Click += async (_, _) => await AnsehenAsync(z);
        menue.Items.Add(ansehen);
        if (z.E.Aktion == Aktion.Vorlegen)
        {
            var erledigt = new MenuItem { Header = z.M.Erledigt ? "Wieder als offen vorlegen" : "Als erledigt markieren" };
            erledigt.Click += (_, _) => { App.Mails.ErledigtSetzen(z.M.Id, !z.M.Erledigt); _ = LadenAsync(); };
            menue.Items.Add(erledigt);
        }
        var auswahl = _tabelle.SelectedItems.OfType<MailZeile>().Where(Raeumt).ToList();
        if (auswahl.Count == 0 && Raeumt(z)) auswahl = [z];
        var nicht = auswahl.Where(x => !x.M.Papierkorb).ToList();
        var drin = auswahl.Where(x => x.M.Papierkorb).ToList();
        if (nicht.Count > 0)
        {
            var weg = new MenuItem { Header = nicht.Count == 1 ? "Jetzt in den Papierkorb" : $"{nicht.Count:N0} Mails jetzt in den Papierkorb" };
            weg.Click += (_, _) =>
            {
                var heikel = nicht.Count(x => x.E.Aktion == Aktion.Vorlegen || x.E.Einordnung.Kategorie.Behandlung == Behandlung.Schuetzen);
                if ((nicht.Count > 1 || heikel > 0) && Meldung.Zeigen("In den Papierkorb verschieben?",
                        $"{nicht.Count:N0} Mail(s) kommen in den Multinado-Papierkorb und werden dort nach der eingestellten Frist endgültig gelöscht. Bis dahin kannst du sie zurückholen." +
                        (heikel > 0 ? $"\n\nDarunter sind {heikel:N0} wichtige oder geschützte Mails." : ""),
                        Meldung.Art.Warnung, null, null, 1, "Verschieben", "Abbrechen").Button != 0) return;
                Abrufdienst.InPapierkorb(nicht.Select(x => x.M.Id));
                _status.Text = $"{nicht.Count:N0} Mail(s) werden in den Multinado-Papierkorb verschoben …";
            };
            menue.Items.Add(weg);
        }
        if (drin.Count > 0)
        {
            var zurueck = new MenuItem { Header = drin.Count == 1 ? "Aus dem Papierkorb zurückholen …" : $"{drin.Count:N0} Mails aus dem Papierkorb zurückholen …" };
            zurueck.Click += (_, _) => Zurueckholen(drin);
            menue.Items.Add(zurueck);
        }
        menue.Items.Add(new Separator());
        var a = z.M.Kopf.Absender;
        var dom = z.M.Kopf.AbsenderDomain;
        if (a.Length > 0)
            menue.Items.Add(Untermenue($"Absender {MailAnsicht.Maskiert(a)} künftig als", k => Korrigieren(new Bedingung(Feld.Absender, Vergleich.Gleich, [a]), $"Absender {a}", k)));
        // Keine Domain-Regel für Freemail-Anbieter: sie träfe alle Absender dort, nicht nur diesen
        if (dom.Length > 0 && !MailAnsicht.Freemail.Contains(dom))
            menue.Items.Add(Untermenue($"Domain {MailAnsicht.Maskiert(dom)} künftig als", k => Korrigieren(new Bedingung(Feld.AbsenderDomain, Vergleich.EndetMit, [dom]), $"Domain {dom}", k)));
        if (a.Length > 0)
        {
            var regel = new MenuItem { Header = "Eigene Regel aus dieser Mail anlegen …" };
            regel.Click += (_, _) =>
            {
                var vorlage = new Regel(0, $"Absender {a}", [new Bedingung(Feld.Absender, Vergleich.Gleich, [a])], Kategorie.Normal);
                if (RegelnView.Bearbeiten(vorlage) is { } id) { App.Regeln.HinterSchutzregelnEinreihen(id); _ = LadenAsync(); }
            };
            menue.Items.Add(regel);
        }
        return menue;
    }

    /// <summary>Gehört die Mail zu einem Postfach, das aufräumt (nicht „Nur Vorschau“)?</summary>
    bool Raeumt(MailZeile z) => _raeumt.Contains(z.M.KontoId);
    HashSet<long> _raeumt = [];

    void Zurueckholen(List<MailZeile> mails)
    {
        var absender = mails.Select(m => m.M.Kopf.Absender).Where(a => a.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        // Standardmäßig an: die Mail selbst bleibt ohnehin, die Regel behält auch künftige Mails dieses Absenders
        var regel = absender.Count == 0 ? null : new CheckBox
        {
            IsChecked = true, Margin = new Thickness(0, 0, 0, 12),
            Content = new TextBlock { TextWrapping = TextWrapping.Wrap, Text = absender.Count == 1 ? $"Mails von {absender[0]} künftig behalten (Regel anlegen)" : $"Mails dieser {absender.Count} Absender künftig behalten (Regeln anlegen)" },
        };
        var a = Meldung.Zeigen("Aus dem Papierkorb zurückholen",
            (mails.Count == 1 ? "Die Mail kommt zurück in den Posteingang." : $"Die {mails.Count:N0} Mails kommen zurück in den Posteingang.") +
            " Dort bleibt sie, Multinado räumt sie nicht erneut auf. Künftige Mails desselben Absenders sortiert Multinado aber weiter nach den Regeln, also womöglich wieder in den Papierkorb. " +
            "Eine Behalten-Regel steht oben in der Liste: Mails dieses Absenders bleiben dann einfach liegen und werden auch nicht mehr als wichtig vorgelegt.",
            Meldung.Art.Frage, null, regel, 0, "Zurückholen", "Abbrechen");
        if (a.Button != 0) return;
        if (regel?.IsChecked == true)
        {
            var behalten = App.Kategorien.Alle().FirstOrDefault(k => k.Behandlung == Behandlung.Behalten) ?? App.Kategorien.Alle().FirstOrDefault(k => k.Behandlung == Behandlung.Schuetzen);
            foreach (var x in behalten is null ? [] : absender)
            {
                var b = new Bedingung(Feld.Absender, Vergleich.Gleich, [x]);
                var vorhanden = App.Regeln.Alle().FirstOrDefault(r => r.Bedingungen.Count == 1 && r.Bedingungen[0].Feld == b.Feld && r.Bedingungen[0].Vergleich == b.Vergleich
                    && r.Bedingungen[0].Werte.Count == 1 && string.Equals(r.Bedingungen[0].Werte[0], x, StringComparison.OrdinalIgnoreCase));
                var name = $"Absender {x}: {behalten!.Name}";
                var id = App.Regeln.Speichern(vorhanden is not null ? vorhanden with { Name = name, Kategorie = behalten, Aktiv = true } : new Regel(0, name, [b], behalten));
                App.Regeln.HinterSchutzregelnEinreihen(id);
            }
        }
        Abrufdienst.Zurueckholen(mails.Select(m => m.M.Id));
        _status.Text = $"{mails.Count:N0} Mail(s) werden zurückgeholt …";
    }

    void PapierkorbLeeren()
    {
        var alle = _zeilen.Where(z => z.M.Papierkorb && Raeumt(z)).ToList();
        var korb = alle.Where(z => z.E.Einordnung.Kategorie.Behandlung != Behandlung.Schuetzen).ToList();
        var geschuetzt = alle.Count - korb.Count;
        if (korb.Count == 0)
        {
            if (geschuetzt > 0) UiHelfer.Info($"Im Papierkorb liegen nur geschützte Mails ({geschuetzt:N0}). Sie werden nie gelöscht.");
            return;
        }
        var konten = korb.Select(z => z.M.KontoId).Distinct().ToList();
        var a = Meldung.Zeigen("Papierkorb leeren?",
            $"{korb.Count:N0} Mails im Multinado-Papierkorb werden sofort endgültig vom Mailserver gelöscht" +
            (konten.Count > 1 ? $" (in {konten.Count} Postfächern)." : ".") +
            (geschuetzt > 0 ? $" {geschuetzt:N0} geschützte Mails (z. B. Kennzeichen „behalten“) bleiben liegen." : "") + "\n\nDas lässt sich nicht rückgängig machen. " +
            "Ausnahme Gmail: Dort landen die Mails im Gmail-Papierkorb, den Gmail nach 30 Tagen selbst leert; Mails, die zusätzlich noch im Posteingang oder unter einem anderen Label liegen, löscht Multinado nicht.",
            Meldung.Art.Warnung, null, null, 1, "Endgültig löschen", "Abbrechen");
        if (a.Button != 0) return;
        Abrufdienst.EndgueltigLoeschen(korb.Select(z => z.M.Id));
        _status.Text = "Der Papierkorb wird geleert …";
    }

    static MenuItem Untermenue(string titel, Action<Kategorie> aktion)
    {
        var m = new MenuItem { Header = titel };
        foreach (var k in App.Kategorien.Alle())
        {
            var kat = k;
            var eintrag = new MenuItem { Header = MailAnsicht.Maskiert(k.Anzeige) };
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
        var vorhanden = App.Regeln.Alle().FirstOrDefault(r => r.Bedingungen.Count == 1 && r.Bedingungen[0].Feld == b.Feld && r.Bedingungen[0].Vergleich == b.Vergleich
            && r.Bedingungen[0].Werte.Count == 1 && string.Equals(r.Bedingungen[0].Werte[0], b.Werte[0], StringComparison.OrdinalIgnoreCase));
        var name = $"{beschreibung}: {kategorie.Name}";
        var id = App.Regeln.Speichern(vorhanden is not null ? vorhanden with { Name = name, Kategorie = kategorie, Aktiv = true } : new Regel(0, name, [b], kategorie));
        App.Regeln.HinterSchutzregelnEinreihen(id);
        _status.Text = $"Regel „{name}“ gespeichert und oben in die Regelliste eingefügt (direkt hinter den Schutzregeln). Die Liste wurde neu bewertet.";
        _ = LadenAsync();
    }

    static bool s_oeffnet;

    static async Task AnsehenAsync(MailZeile z)
    {
        if (s_oeffnet) return;   // mehrfacher Doppelklick öffnet nicht mehrere Fenster
        s_oeffnet = true;
        var cursor = System.Windows.Input.Mouse.OverrideCursor;
        System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
        try
        {
            var k = App.Konten.Alle().FirstOrDefault(x => x.Id == z.M.KontoId);
            var pw = k is null ? null : Passwortschutz.Lesen(k.PasswortGeschuetzt);
            if (k is null || pw is null) { UiHelfer.Fehler("Das Postfach dieser Mail ist nicht mehr eingerichtet oder hat kein Passwort."); return; }
            MailInhalt inhalt;
            try { inhalt = await ImapDienst.InhaltLesenAsync(new ImapZugang(k.ImapServer, k.ImapPort, k.Ssl, k.Benutzer, pw), z.M.Ordner, z.M.Uid); }
            catch (Exception ex) { UiHelfer.Fehler("Die Mail konnte nicht geladen werden. Vielleicht wurde sie inzwischen auf dem Server verschoben oder gelöscht.\n\n" + ImapDienst.Fehlertext(ex)); return; }
            MailAnsicht.Zeigen(inhalt, z.Einordnung, z.Regel);
        }
        finally { s_oeffnet = false; System.Windows.Input.Mouse.OverrideCursor = cursor; }
    }
}
