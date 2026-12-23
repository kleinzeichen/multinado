using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.IO;
using Multinado.Domain;
using Multinado.Export;
using Multinado.Import;

namespace Multinado.App.Views;

/// <summary>Regel in Anzeigeform für die Tabelle.</summary>
public sealed record RegelZeile(Regel Regel)
{
    public string Name => Regel.Name;
    public string Bedingung => string.Join("  UND  ", Regel.Bedingungen.Select(Beschreiben));
    public string Einordnung => Regel.Kategorie.Id == 0 ? "(Einordnung fehlt)" : Regel.Kategorie.Anzeige;
    public string Frist => Regel.Kategorie.Behandlung != Behandlung.NachFrist ? "" : Regel.FristTage is { } t ? $"{t} Tage (eigene)" : $"{Regel.Kategorie.FristTage ?? 0} Tage (aus Einordnung)";
    public bool Aktiv => Regel.Aktiv;
    public int Reihenfolge => Regel.Reihenfolge;

    public static string Beschreiben(Bedingung b) =>
        b.Feld is Feld.AbmeldeLink || (b.Feld is Feld.SpamOrdner && b.Werte.Count == 0)
            ? Klartext.Felder[b.Feld]
            : b.Feld is Feld.SpamOrdner
                ? $"Im Spam-Ordner und Absender-Domain endet mit: {string.Join(", ", b.Werte)}"
                : $"{Klartext.Felder[b.Feld]} {Klartext.Vergleiche[b.Vergleich]}: {string.Join(", ", b.Werte)}";
}

/// <summary>Filterregeln: anlegen, bearbeiten, löschen, ein- und ausschalten.</summary>
public sealed class RegelnView : UserControl
{
    readonly DataGrid _tabelle = new();
    readonly Button _alle = UiHelfer.Knopf("Alle einschalten", (_, _) => { }, true);

    public RegelnView()
    {
        var oben = new StackPanel();
        _alle.Click += (_, _) => AlleUmschalten();
        oben.Children.Add(UiHelfer.Titel("Regeln"));
        oben.Children.Add(UiHelfer.Hinweis("Regeln legen fest, wie Multinado Mails einordnet. Die Liste wird von oben nach unten geprüft: Die erste passende Regel entscheidet. Die Spalte „Reihenfolge“ bestimmt den Platz; kleinere Zahlen stehen weiter oben."));
        oben.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Neue Regel …", (_, _) => Oeffnen(null)),
            UiHelfer.Knopf("Bearbeiten …", (_, _) => { if (_tabelle.SelectedItem is RegelZeile z) Oeffnen(z.Regel); }, true),
            UiHelfer.Knopf("Einordnungen …", (_, _) => (App.Hauptfenster as MainWindow)?.Anzeigen("Einordnungen"), true),
            UiHelfer.Knopf("Löschen", (_, _) => Loeschen(), true),
            _alle,
            UiHelfer.Knopf("Liste importieren …", (_, _) => Importieren(), true),
            UiHelfer.Knopf("Regeln exportieren …", (_, _) => Exportieren(), true)));
        _alle.ToolTip = "Schaltet alle Regeln auf einmal ein oder aus. Einzelne Regeln schaltest du mit dem Haken in der Spalte „Aktiv“.";
        var haken = new FrameworkElementFactory(typeof(CheckBox));
        haken.SetBinding(ToggleButton.IsCheckedProperty, new Binding("Aktiv") { Mode = BindingMode.OneWay });
        haken.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        haken.SetValue(ToolTipProperty, "Regel ein- oder ausschalten (wird sofort gespeichert)");
        haken.AddHandler(ToggleButton.ClickEvent, new RoutedEventHandler((s, _) =>
        {
            if (s is CheckBox { DataContext: RegelZeile z } c) { App.Regeln.AktivSetzen(z.Regel.Id, c.IsChecked == true); Laden(); }
        }));
        _tabelle.Columns.Add(new DataGridTemplateColumn { Header = "Aktiv", CellTemplate = new DataTemplate { VisualTree = haken }, Width = new DataGridLength(60) });
        _tabelle.Columns.Add(new DataGridTextColumn { Header = "Reihenfolge", Binding = new Binding("Reihenfolge"), Width = new DataGridLength(95), CanUserSort = false });
        foreach (var (kopf, feld, breite) in new[] { ("Name", "Name", 220.0), ("Wenn …", "Bedingung", 330.0), ("… dann", "Einordnung", 260.0), ("Frist", "Frist", 120.0) })
            _tabelle.Columns.Add(new DataGridTextColumn { Header = kopf, Binding = new Binding(feld), Width = new DataGridLength(breite, DataGridLengthUnitType.Star), MinWidth = 60, CanUserSort = false });
        _tabelle.MouseDoubleClick += (_, _) => { if (_tabelle.SelectedItem is RegelZeile z) Oeffnen(z.Regel); };
        var d = new DockPanel();
        DockPanel.SetDock(oben, Dock.Top);
        d.Children.Add(oben); d.Children.Add(_tabelle);
        Content = d;
        Laden();
    }

    void Laden(long? markieren = null)
    {
        var regeln = App.Regeln.Alle();
        var zeilen = regeln.Select(r => new RegelZeile(r)).ToList();
        _tabelle.ItemsSource = zeilen;
        if (markieren is { } id && zeilen.FirstOrDefault(z => z.Regel.Id == id) is { } m) { _tabelle.SelectedItem = m; _tabelle.ScrollIntoView(m); }
        _alleAn = regeln.Count > 0 && regeln.All(r => r.Aktiv);
        _alle.Content = _alleAn ? "Alle ausschalten" : "Alle einschalten";
        _alle.IsEnabled = regeln.Count > 0;
    }

    bool _alleAn;

    void AlleUmschalten()
    {
        App.Regeln.AlleAktivSetzen(!_alleAn);
        Laden();
    }

    static bool Zeigen(Microsoft.Win32.CommonDialog d) => (UiHelfer.Besitzer() is { } b ? d.ShowDialog(b) : d.ShowDialog()) == true;

    /// <summary>Absender- und Domainlisten aus CSV/TXT/XLSX als Regeln übernehmen (je eine Regel für Adressen und für Domains).</summary>
    void Importieren()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Title = "Absender- oder Domainliste importieren", Filter = "Listen (*.csv;*.txt;*.xlsx)|*.csv;*.txt;*.xlsx|Alle Dateien (*.*)|*.*" };
        if (!Zeigen(dlg)) return;
        ImportListe liste;
        try { liste = ListenImport.Lesen(dlg.FileName); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            UiHelfer.Fehler("Die Datei konnte nicht gelesen werden: " + ex.Message);
            return;
        }
        if (liste.Adressen.Count + liste.Domains.Count == 0)
        {
            UiHelfer.Info("In der Datei wurden keine Mailadressen oder Domains gefunden. Erwartet wird je Zelle oder Zeile ein Eintrag, z. B. „info@shop.de“ oder „shop.de“.");
            return;
        }
        var kategorien = App.Kategorien.Alle();
        var auswahl = UiHelfer.Auswahl(kategorien.Select(k => k.Anzeige), kategorien.FirstOrDefault(k => k.Behandlung == Behandlung.Vorlegen)?.Anzeige);
        auswahl.MinWidth = 360; auswahl.Margin = new Thickness(0, 4, 0, 8);
        var zusatz = new StackPanel();
        zusatz.Children.Add(new TextBlock { Text = "Diese Mails einordnen als:" });
        zusatz.Children.Add(auswahl);
        var beispiele = string.Join(", ", liste.Adressen.Concat(liste.Domains).Take(5)) + (liste.Adressen.Count + liste.Domains.Count > 5 ? " …" : "");
        var antwort = Meldung.Zeigen("Liste importieren",
            $"Gefunden: {liste.Adressen.Count:N0} Mailadressen und {liste.Domains.Count:N0} Domains" + (liste.Uebersprungen > 0 ? $" ({liste.Uebersprungen:N0} Einträge übersprungen, z. B. Überschriften)" : "") +
            $".\nBeispiele: {beispiele}\n\nMultinado legt dafür " + (liste.Adressen.Count > 0 && liste.Domains.Count > 0 ? "zwei Regeln" : "eine Regel") +
            " direkt hinter den Schutzregeln an. Du kannst sie danach wie jede andere Regel bearbeiten, verschieben oder löschen.",
            Meldung.Art.Frage, null, zusatz, 1, "Regeln anlegen", "Abbrechen");
        if (antwort.Button != 0 || auswahl.SelectedIndex < 0) return;
        var kategorie = kategorien[auswahl.SelectedIndex];
        var frei = liste.Domains.Where(MailAnsicht.Freemail.Contains).ToList();
        if (frei.Count > 0 && kategorie.Behandlung is Behandlung.Sofort or Behandlung.NachFrist &&
            Meldung.Zeigen("Freemail-Domains in der Liste",
                $"Die Liste enthält Domains großer Mailanbieter ({string.Join(", ", frei)}). Eine Regel dafür träfe alle Absender dort, auch Freunde, Kunden und Behörden, und würde ihre Mails in den Papierkorb legen.\n\nDiese Domains weglassen?",
                Meldung.Art.Warnung, null, null, 0, "Weglassen", "Trotzdem übernehmen").Button != 1)
            liste = liste with { Domains = [.. liste.Domains.Except(frei)] };
        if (liste.Adressen.Count + liste.Domains.Count == 0) return;
        var name = Path.GetFileNameWithoutExtension(dlg.FileName);
        if (name.Length > 40) name = name[..40];
        if (liste.Domains.Count > 0)
            App.Regeln.HinterSchutzregelnEinreihen(App.Regeln.Speichern(new Regel(0, $"Import {name}: Domains", Feld.AbsenderDomain, Vergleich.EndetMit, liste.Domains, kategorie, null, 9999)));
        if (liste.Adressen.Count > 0)
            App.Regeln.HinterSchutzregelnEinreihen(App.Regeln.Speichern(new Regel(0, $"Import {name}: Absender", Feld.Absender, Vergleich.Gleich, liste.Adressen, kategorie, null, 9999)));
        Laden();
        UiHelfer.Info("Erledigt. Die neuen Regeln stehen oben in der Liste, direkt hinter den Schutzregeln. Sie wirken ab dem nächsten Abruf.");
    }

    void Exportieren()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog { Title = "Regeln exportieren", FileName = $"Multinado-Regeln {DateTime.Now:yyyy-MM-dd}.xlsx", Filter = "Excel-Tabelle (*.xlsx)|*.xlsx", DefaultExt = ".xlsx", AddExtension = true };
        if (!Zeigen(dlg)) return;
        try
        {
            var zeilen = App.Regeln.Alle().Select(r => new RegelZeile(r)).Select(z => (IReadOnlyList<string>)
                [z.Reihenfolge.ToString(), z.Aktiv ? "ja" : "nein", z.Name, z.Bedingung, z.Einordnung, z.Frist]);
            XlsxExport.Schreiben(dlg.FileName, "Regeln", ["Reihenfolge", "Aktiv", "Name", "Wenn …", "… dann", "Frist"], zeilen);
            UiHelfer.Info($"Gespeichert: {dlg.FileName}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { UiHelfer.Fehler("Die Datei konnte nicht gespeichert werden: " + ex.Message); }
    }

    void Loeschen()
    {
        if (_tabelle.SelectedItem is not RegelZeile z) return;
        if (!UiHelfer.Frage($"Regel „{z.Name}“ löschen?\n\nWenn du sie nur vorübergehend nicht brauchst, nimm stattdessen den Haken in der Spalte „Aktiv“ heraus.", "Löschen", "Abbrechen")) return;
        App.Regeln.Loeschen(z.Regel.Id);
        Laden();
    }

    void Oeffnen(Regel? r)
    {
        if (Bearbeiten(r ?? new Regel(0, "", Feld.Betreff, Vergleich.Enthaelt, [], Kategorie.Normal)) is { } id) Laden(id);
    }

    /// <summary>Bearbeitungsdialog (auch aus der Übersicht). Gibt die Id der gespeicherten Regel zurück oder null bei Abbruch.</summary>
    public static long? Bearbeiten(Regel r)
    {
        if (r.Id == 0 && r.Reihenfolge == 0) r = r with { Reihenfolge = (App.Regeln.Alle().Select(x => x.Reihenfolge).DefaultIfEmpty(0).Max() / 10 + 1) * 10 };
        var kategorien = App.Kategorien.Alle();
        if (r.Kategorie.Id == 0 && kategorien.Count > 0) r = r with { Kategorie = kategorien.FirstOrDefault(k => k.Id == Kategorie.Wichtig.Id) ?? kategorien[0] };
        const string T = "Regel bearbeiten";
        var name = new TextBox { Text = r.Name };
        var kategorie = new ComboBox { ItemsSource = kategorien, DisplayMemberPath = nameof(Kategorie.Anzeige), HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 220,
            SelectedItem = kategorien.FirstOrDefault(k => k.Id == r.Kategorie.Id) };
        var frist = new TextBox { Text = r.FristTage?.ToString() ?? "", Width = 90, HorizontalAlignment = HorizontalAlignment.Left };
        var reihenfolge = new TextBox { Text = r.Reihenfolge.ToString(), Width = 90, HorizontalAlignment = HorizontalAlignment.Left };
        var aktiv = new CheckBox { Content = "Regel ist eingeschaltet", IsChecked = r.Aktiv };
        var fehler = UiHelfer.Hinweis("");

        // Bedingungen: je Bedingung ein Tab, alle müssen passen (UND)
        var tabs = new TabControl { Margin = new Thickness(0, 4, 0, 8), MinHeight = 250 };
        var bedingungen = new List<(ComboBox Feld, ComboBox Vergleich, TextBox Werte, Border Erklaerung)>();
        void TitelSetzen()
        {
            for (var i = 0; i < tabs.Items.Count; i++) ((TabItem)tabs.Items[i]).Header = $"Bedingung {i + 1}";
        }
        void Hinzufuegen(Bedingung b)
        {
            var feld = UiHelfer.Auswahl(Klartext.Felder.Values, Klartext.Felder[b.Feld]);
            var vergleich = UiHelfer.Auswahl(Klartext.Vergleiche.Values, Klartext.Vergleiche[b.Vergleich]);
            var werte = new TextBox { Text = string.Join("\n", b.Werte), AcceptsReturn = true, Height = 110, TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            void Sichtbarkeit()
            {
                var f = Klartext.Zurueck(Klartext.Felder, feld.SelectedItem as string ?? "");
                werte.IsEnabled = f != Feld.AbmeldeLink;
                vergleich.IsEnabled = f is not (Feld.AbmeldeLink or Feld.SpamOrdner);
                if (f == Feld.SpamOrdner) vergleich.SelectedItem = Klartext.Vergleiche[Vergleich.EndetMit];
            }
            feld.SelectionChanged += (_, _) => Sichtbarkeit();
            Sichtbarkeit();
            var g = UiHelfer.Formular();
            UiHelfer.Zeile(g, T, "Prüfen", feld);
            UiHelfer.Zeile(g, T, "Vergleich", vergleich);
            UiHelfer.Zeile(g, T, "Suchbegriffe", werte);
            var erkl = UiHelfer.Erklaerung(T, ("Prüfen", feld), ("Vergleich", vergleich), ("Suchbegriffe", werte));
            var inhalt = new StackPanel { Margin = new Thickness(8) };
            inhalt.Children.Add(g); inhalt.Children.Add(erkl);
            var tab = new TabItem { Content = inhalt };
            tabs.Items.Add(tab);
            bedingungen.Add((feld, vergleich, werte, erkl));
            TitelSetzen();
            tabs.SelectedItem = tab;
        }
        foreach (var b in r.Bedingungen.DefaultIfEmpty(new Bedingung(Feld.Betreff, Vergleich.Enthaelt, []))) Hinzufuegen(b);
        var entfernen = UiHelfer.Knopf("Bedingung entfernen", (_, _) =>
        {
            if (tabs.Items.Count <= 1 || tabs.SelectedIndex < 0) return;
            var i = tabs.SelectedIndex;
            tabs.Items.RemoveAt(i); bedingungen.RemoveAt(i);
            TitelSetzen();
            tabs.SelectedIndex = Math.Min(i, tabs.Items.Count - 1);
        }, true);
        entfernen.ToolTip = "Entfernt die gerade gewählte Bedingung. Eine Regel braucht mindestens eine Bedingung.";
        var hinzu = UiHelfer.Knopf("Bedingung hinzufügen", (_, _) => Hinzufuegen(new Bedingung(Feld.Betreff, Vergleich.Enthaelt, [])), true);
        hinzu.ToolTip = HilfeTexte.Feld(T, "Bedingungen");

        void FristSichtbarkeit() => frist.IsEnabled = (kategorie.SelectedItem as Kategorie)?.Behandlung == Behandlung.NachFrist;
        kategorie.SelectionChanged += (_, _) => FristSichtbarkeit();
        FristSichtbarkeit();

        var oben = UiHelfer.Formular();
        UiHelfer.Zeile(oben, T, "Name", name);
        var unten = UiHelfer.Formular();
        UiHelfer.Zeile(unten, T, "Einordnung", kategorie);
        UiHelfer.Zeile(unten, T, "Eigene Frist (Tage)", frist);
        UiHelfer.Zeile(unten, T, "Reihenfolge", reihenfolge);
        UiHelfer.Zeile(unten, T, "Regel ist eingeschaltet", aktiv, "");

        var p = new StackPanel();
        p.Children.Add(oben);
        p.Children.Add(UiHelfer.Abschnitt("Wenn alle Bedingungen passen …"));
        p.Children.Add(UiHelfer.Leiste(hinzu, entfernen));
        p.Children.Add(tabs);
        p.Children.Add(UiHelfer.Abschnitt("… dann"));
        p.Children.Add(unten);
        p.Children.Add(UiHelfer.Erklaerung(T, ("Name", name), ("Einordnung", kategorie), ("Eigene Frist (Tage)", frist), ("Reihenfolge", reihenfolge), ("Regel ist eingeschaltet", aktiv)));
        Window? fenster = null;
        long gespeichert = 0;
        p.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Speichern", (_, _) =>
            {
                try
                {
                    int? fristTage = null;
                    if (frist.IsEnabled && frist.Text.Trim().Length > 0)
                        fristTage = int.TryParse(frist.Text.Trim(), out var t) && t >= 0 ? t : throw new ArgumentException("Die Frist muss eine ganze Zahl ab 0 sein.");
                    if (!int.TryParse(reihenfolge.Text.Trim(), out var reihe)) throw new ArgumentException("Die Reihenfolge muss eine ganze Zahl sein.");
                    var liste = bedingungen.Select(b =>
                    {
                        var f = Klartext.Zurueck(Klartext.Felder, b.Feld.SelectedItem as string ?? "");
                        return new Bedingung(f, Klartext.Zurueck(Klartext.Vergleiche, b.Vergleich.SelectedItem as string ?? ""),
                            f == Feld.AbmeldeLink ? [] : Data.RegelnRepository.Werte(b.Werte.Text));
                    }).ToList();
                    var kat = kategorie.SelectedItem as Kategorie ?? throw new ArgumentException("Bitte eine Einordnung wählen.");
                    var neu = new Regel(r.Id, name.Text, liste, kat, fristTage, reihe, aktiv.IsChecked == true);
                    gespeichert = App.Regeln.Speichern(neu);
                    fenster!.DialogResult = true;
                }
                catch (ArgumentException ex) { fehler.Text = ex.Message; fehler.Foreground = UiHelfer.Pinsel("Fehler"); }
            }),
            UiHelfer.Knopf("Abbrechen", (_, _) => fenster!.DialogResult = false, true)));
        p.Children.Add(fehler);
        fenster = UiHelfer.Dialog(r.Id == 0 ? "Neue Regel" : "Regel bearbeiten", UiHelfer.Rollbar(p), 720, 820, hilfeThema: T);
        return fenster.ShowDialog() == true ? gespeichert : null;
    }
}
