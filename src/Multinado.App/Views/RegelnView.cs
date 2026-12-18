using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using Multinado.Domain;

namespace Multinado.App.Views;

/// <summary>Regel in Anzeigeform für die Tabelle.</summary>
public sealed record RegelZeile(Regel Regel)
{
    public string Name => Regel.Name;
    public string Bedingung => Regel.Feld is Feld.AbmeldeLink || (Regel.Feld is Feld.SpamOrdner && Regel.Werte.Count == 0)
        ? Klartext.Felder[Regel.Feld]
        : Regel.Feld is Feld.SpamOrdner
            ? $"Im Spam-Ordner und Absender-Domain endet mit: {string.Join(", ", Regel.Werte)}"
            : $"{Klartext.Felder[Regel.Feld]} {Klartext.Vergleiche[Regel.Vergleich]}: {string.Join(", ", Regel.Werte)}";
    public string Einordnung => Klartext.Kategorien[Regel.Kategorie];
    public string Frist => Regel.FristTage is { } t ? $"{t} Tage" : "";
    public bool Aktiv => Regel.Aktiv;
    public int Reihenfolge => Regel.Reihenfolge;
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
        oben.Children.Add(UiHelfer.Hinweis("Regeln legen fest, wie Multinado Mails einordnet. Passen mehrere Regeln, gilt: Geschützt vor Wichtig vor Spam-Verdacht vor Unerwünscht vor Newsletter. So landet eine Rechnung nie im Papierkorb, nur weil sie auch einen Abmeldelink hat."));
        oben.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Neue Regel …", (_, _) => Bearbeiten(null)),
            UiHelfer.Knopf("Bearbeiten …", (_, _) => { if (_tabelle.SelectedItem is RegelZeile z) Bearbeiten(z.Regel); }, true),
            UiHelfer.Knopf("Löschen", (_, _) => Loeschen(), true),
            _alle));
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
        foreach (var (kopf, feld, breite) in new[] { ("Name", "Name", 230.0), ("Wenn …", "Bedingung", 330.0), ("… dann", "Einordnung", 290.0), ("Frist", "Frist", 80.0) })
            _tabelle.Columns.Add(new DataGridTextColumn { Header = kopf, Binding = new Binding(feld), Width = new DataGridLength(breite, DataGridLengthUnitType.Star), MinWidth = 60 });
        _tabelle.MouseDoubleClick += (_, _) => { if (_tabelle.SelectedItem is RegelZeile z) Bearbeiten(z.Regel); };
        var d = new DockPanel();
        DockPanel.SetDock(oben, Dock.Top);
        d.Children.Add(oben); d.Children.Add(_tabelle);
        Content = d;
        Laden();
    }

    void Laden()
    {
        var regeln = App.Regeln.Alle();
        _tabelle.ItemsSource = regeln.Select(r => new RegelZeile(r)).ToList();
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

    void Loeschen()
    {
        if (_tabelle.SelectedItem is not RegelZeile z) return;
        if (!UiHelfer.Frage($"Regel „{z.Name}“ löschen?\n\nWenn du sie nur vorübergehend nicht brauchst, nimm stattdessen den Haken in der Spalte „Aktiv“ heraus.", "Löschen", "Abbrechen")) return;
        App.Regeln.Loeschen(z.Regel.Id);
        Laden();
    }

    void Bearbeiten(Regel? r)
    {
        r ??= new Regel(0, "", Feld.Betreff, Vergleich.Enthaelt, [], Kategorie.Wichtig, null, (App.Regeln.Alle().Select(x => x.Reihenfolge).DefaultIfEmpty(0).Max() / 10 + 1) * 10);
        var name = new TextBox { Text = r.Name };
        var feld = UiHelfer.Auswahl(Klartext.Felder.Values, Klartext.Felder[r.Feld]);
        var vergleich = UiHelfer.Auswahl(Klartext.Vergleiche.Values, Klartext.Vergleiche[r.Vergleich]);
        var werte = new TextBox { Text = string.Join("\n", r.Werte), AcceptsReturn = true, Height = 120, TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var kategorie = UiHelfer.Auswahl(Klartext.Kategorien.Where(k => k.Key != Kategorie.Normal).Select(k => k.Value), Klartext.Kategorien[r.Kategorie]);
        var frist = new TextBox { Text = r.FristTage?.ToString() ?? "", Width = 90, HorizontalAlignment = HorizontalAlignment.Left };
        var reihenfolge = new TextBox { Text = r.Reihenfolge.ToString(), Width = 90, HorizontalAlignment = HorizontalAlignment.Left };
        var aktiv = new CheckBox { Content = "Regel ist eingeschaltet", IsChecked = r.Aktiv };
        var fehler = UiHelfer.Hinweis("");

        void Sichtbarkeit()
        {
            var f = Klartext.Zurueck(Klartext.Felder, feld.SelectedItem as string ?? "");
            var ohne = f == Feld.AbmeldeLink;
            werte.IsEnabled = !ohne;
            vergleich.IsEnabled = !ohne && f != Feld.SpamOrdner;
            if (f == Feld.SpamOrdner) vergleich.SelectedItem = Klartext.Vergleiche[Vergleich.EndetMit];
            frist.IsEnabled = Klartext.Zurueck(Klartext.Kategorien, kategorie.SelectedItem as string ?? "") == Kategorie.Newsletter;
        }
        feld.SelectionChanged += (_, _) => Sichtbarkeit();
        kategorie.SelectionChanged += (_, _) => Sichtbarkeit();
        Sichtbarkeit();

        var g = UiHelfer.Formular();
        const string T = "Regel bearbeiten";
        foreach (var (feldName, eingabe) in new (string, FrameworkElement)[] { ("Name", name), ("Prüfen", feld), ("Vergleich", vergleich), ("Suchbegriffe", werte), ("Einordnung", kategorie), ("Eigene Frist (Tage)", frist), ("Reihenfolge", reihenfolge) })
            UiHelfer.Zeile(g, T, feldName, eingabe);
        UiHelfer.Zeile(g, T, "Regel ist eingeschaltet", aktiv, "");


        var p = new StackPanel();
        p.Children.Add(g);
        p.Children.Add(UiHelfer.Erklaerung(T, ("Name", name), ("Prüfen", feld), ("Vergleich", vergleich), ("Suchbegriffe", werte), ("Einordnung", kategorie), ("Eigene Frist (Tage)", frist), ("Reihenfolge", reihenfolge), ("Regel ist eingeschaltet", aktiv)));
        Window? fenster = null;
        p.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Speichern", (_, _) =>
            {
                try
                {
                    int? fristTage = null;
                    if (frist.IsEnabled && frist.Text.Trim().Length > 0)
                        fristTage = int.TryParse(frist.Text.Trim(), out var t) && t >= 0 ? t : throw new ArgumentException("Die Frist muss eine ganze Zahl ab 0 sein.");
                    if (!int.TryParse(reihenfolge.Text.Trim(), out var reihe)) throw new ArgumentException("Die Reihenfolge muss eine ganze Zahl sein.");
                    var f = Klartext.Zurueck(Klartext.Felder, feld.SelectedItem as string ?? "");
                    var neu = new Regel(r.Id, name.Text, f, Klartext.Zurueck(Klartext.Vergleiche, vergleich.SelectedItem as string ?? ""),
                        f == Feld.AbmeldeLink ? [] : Data.RegelnRepository.Werte(werte.Text),
                        Klartext.Zurueck(Klartext.Kategorien, kategorie.SelectedItem as string ?? ""), fristTage, reihe, aktiv.IsChecked == true);
                    App.Regeln.Speichern(neu);
                    fenster!.DialogResult = true;
                }
                catch (ArgumentException ex) { fehler.Text = ex.Message; fehler.Foreground = UiHelfer.Pinsel("Fehler"); }
            }),
            UiHelfer.Knopf("Abbrechen", (_, _) => fenster!.DialogResult = false, true)));
        p.Children.Add(fehler);
        fenster = UiHelfer.Dialog(r.Id == 0 ? "Neue Regel" : "Regel bearbeiten", UiHelfer.Rollbar(p), 700, 760, hilfeThema: T);
        if (fenster.ShowDialog() == true) Laden();
    }
}
