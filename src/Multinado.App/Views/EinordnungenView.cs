using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Multinado.Domain;

namespace Multinado.App.Views;

/// <summary>Einordnung in Anzeigeform für die Tabelle.</summary>
public sealed record EinordnungZeile(Kategorie K, int Regeln)
{
    public string Name => K.Name;
    public string Behandlung => Klartext.BehandlungKurz(K.Behandlung, K.FristTage);
    public int Reihenfolge => K.Reihenfolge;
    public string Beschreibung => K.Beschreibung;
}

/// <summary>Die Liste der Einordnungen: anlegen, bearbeiten, löschen. Regeln verweisen auf eine Einordnung.</summary>
public sealed class EinordnungenView : UserControl
{
    const string T = "Einordnung bearbeiten";
    readonly DataGrid _tabelle = new();

    public EinordnungenView()
    {
        var oben = new StackPanel();
        oben.Children.Add(UiHelfer.Titel("Einordnungen"));
        oben.Children.Add(UiHelfer.Hinweis("Eine Einordnung legt fest, was mit den Mails geschieht, die eine Regel ihr zuordnet: vorlegen, schützen, nach einer Frist oder sofort in den Papierkorb, nur markieren oder nichts tun. Du kannst eigene Einordnungen anlegen, z. B. „Vereinspost – nach 14 Tagen in den Papierkorb“, und in den Regeln verwenden."));
        oben.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Neue Einordnung …", (_, _) => Bearbeiten(null)),
            UiHelfer.Knopf("Bearbeiten …", (_, _) => { if (_tabelle.SelectedItem is EinordnungZeile z) Bearbeiten(z.K); }, true),
            UiHelfer.Knopf("Löschen …", (_, _) => Loeschen(), true),
            UiHelfer.Knopf("Regeln …", (_, _) => (App.Hauptfenster as MainWindow)?.Anzeigen("Regeln"), true)));
        foreach (var (kopf, feld, breite) in new[] { ("Name", "Name", 180.0), ("Was passiert", "Behandlung", 240.0), ("Regeln", "Regeln", 70.0), ("Reihenfolge", "Reihenfolge", 90.0), ("Wofür", "Beschreibung", 380.0) })
            _tabelle.Columns.Add(new DataGridTextColumn { Header = kopf, Binding = new Binding(feld), Width = new DataGridLength(breite, breite > 100 ? DataGridLengthUnitType.Star : DataGridLengthUnitType.Pixel), MinWidth = 60 });
        _tabelle.MouseDoubleClick += (_, e) => { if (e.OriginalSource is FrameworkElement { DataContext: EinordnungZeile z }) Bearbeiten(z.K); };
        _tabelle.ContextMenu = new ContextMenu();
        _tabelle.ContextMenuOpening += (_, e) =>
        {
            if (e.OriginalSource is not FrameworkElement { DataContext: EinordnungZeile z }) { e.Handled = true; return; }
            _tabelle.SelectedItem = z;
            var m = new ContextMenu();
            var b = new MenuItem { Header = "Bearbeiten …", FontWeight = FontWeights.SemiBold };
            b.Click += (_, _) => Bearbeiten(z.K);
            var l = new MenuItem { Header = "Löschen …" };
            l.Click += (_, _) => Loeschen();
            m.Items.Add(b); m.Items.Add(new Separator()); m.Items.Add(l);
            _tabelle.ContextMenu = m;
        };
        var d = new DockPanel();
        DockPanel.SetDock(oben, Dock.Top);
        d.Children.Add(oben); d.Children.Add(_tabelle);
        Content = d;
        Laden();
    }

    void Laden(long? markieren = null)
    {
        var regeln = App.Regeln.Alle();
        var zeilen = App.Kategorien.Alle().Select(k => new EinordnungZeile(k, regeln.Count(r => r.Kategorie.Id == k.Id))).ToList();
        _tabelle.ItemsSource = zeilen;
        if (markieren is { } id && zeilen.FirstOrDefault(z => z.K.Id == id) is { } m) { _tabelle.SelectedItem = m; _tabelle.ScrollIntoView(m); }
    }

    void Loeschen()
    {
        if (_tabelle.SelectedItem is not EinordnungZeile z) return;
        var andere = App.Kategorien.Alle().Where(k => k.Id != z.K.Id).ToList();
        if (z.Regeln == 0)
        {
            if (!UiHelfer.Frage($"Einordnung „{z.Name}“ löschen?", "Löschen", "Abbrechen")) return;
            App.Kategorien.Loeschen(z.K.Id);
            Laden();
            return;
        }
        if (andere.Count == 0) { UiHelfer.Info("Die letzte Einordnung kann nicht gelöscht werden, solange Regeln sie benutzen."); return; }
        var ersatz = new ComboBox { ItemsSource = andere, DisplayMemberPath = nameof(Kategorie.Anzeige), SelectedIndex = 0, MinWidth = 300, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12) };
        var a = Meldung.Zeigen("Einordnung löschen", $"Die Einordnung „{z.Name}“ wird von {z.Regeln} Regel(n) benutzt. Welche Einordnung sollen diese Regeln stattdessen bekommen?",
            Meldung.Art.Frage, null, ersatz, 1, "Löschen und ersetzen", "Abbrechen");
        if (a.Button != 0 || ersatz.SelectedItem is not Kategorie k) return;
        App.Kategorien.Loeschen(z.K.Id, k.Id);
        Laden(k.Id);
    }

    void Bearbeiten(Kategorie? k)
    {
        k ??= new Kategorie(0, "", Behandlung.NachFrist, 7, (App.Kategorien.Alle().Select(x => x.Reihenfolge).DefaultIfEmpty(0).Max() / 10 + 1) * 10);
        var name = new TextBox { Text = k.Name };
        var behandlung = UiHelfer.Auswahl(Klartext.Behandlungen.Values, Klartext.Behandlungen[k.Behandlung]);
        var frist = new TextBox { Text = k.FristTage?.ToString() ?? "7", Width = 90, HorizontalAlignment = HorizontalAlignment.Left };
        var reihenfolge = new TextBox { Text = k.Reihenfolge.ToString(), Width = 90, HorizontalAlignment = HorizontalAlignment.Left };
        var beschreibung = new TextBox { Text = k.Beschreibung, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 90, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var fehler = UiHelfer.Hinweis("");
        void Sichtbarkeit() => frist.IsEnabled = Klartext.Zurueck(Klartext.Behandlungen, behandlung.SelectedItem as string ?? "") == Behandlung.NachFrist;
        behandlung.SelectionChanged += (_, _) => Sichtbarkeit();
        Sichtbarkeit();
        var g = UiHelfer.Formular();
        UiHelfer.Zeile(g, T, "Name", name);
        UiHelfer.Zeile(g, T, "Was passiert", behandlung);
        UiHelfer.Zeile(g, T, "Frist (Tage)", frist);
        UiHelfer.Zeile(g, T, "Reihenfolge", reihenfolge);
        UiHelfer.Zeile(g, T, "Wofür", beschreibung);
        var p = new StackPanel();
        p.Children.Add(g);
        p.Children.Add(UiHelfer.Erklaerung(T, ("Name", name), ("Was passiert", behandlung), ("Frist (Tage)", frist), ("Reihenfolge", reihenfolge), ("Wofür", beschreibung)));
        Window? fenster = null;
        long id = 0;
        p.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Speichern", (_, _) =>
            {
                try
                {
                    var b = Klartext.Zurueck(Klartext.Behandlungen, behandlung.SelectedItem as string ?? "");
                    int? f = null;
                    if (b == Behandlung.NachFrist)
                        f = int.TryParse(frist.Text.Trim(), out var t) && t >= 0 ? t : throw new ArgumentException("Die Frist muss eine ganze Zahl ab 0 sein.");
                    if (!int.TryParse(reihenfolge.Text.Trim(), out var r)) throw new ArgumentException("Die Reihenfolge muss eine ganze Zahl sein.");
                    id = App.Kategorien.Speichern(new Kategorie(k.Id, name.Text, b, f, r, beschreibung.Text));
                    fenster!.DialogResult = true;
                }
                catch (ArgumentException ex) { fehler.Text = ex.Message; fehler.Foreground = UiHelfer.Pinsel("Fehler"); }
            }),
            UiHelfer.Knopf("Abbrechen", (_, _) => fenster!.DialogResult = false, true)));
        p.Children.Add(fehler);
        fenster = UiHelfer.Dialog(k.Id == 0 ? "Neue Einordnung" : "Einordnung bearbeiten", UiHelfer.Rollbar(p), 640, 600, hilfeThema: T);
        if (fenster.ShowDialog() == true) Laden(id);
    }
}
