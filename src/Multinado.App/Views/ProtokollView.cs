using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;
using Multinado.Data;
using Multinado.Domain;
using Multinado.Export;

namespace Multinado.App.Views;

public sealed record ProtokollZeile(ProtokollEintrag E)
{
    public string Zeit => Lokal(E.Zeit);
    public string Absender => E.Absender;
    public string Betreff => E.Betreff;
    public string Einordnung => Enum.TryParse<Kategorie>(E.Kategorie, out var k) ? Klartext.Kategorien[k].Split(" – ")[0] : E.Kategorie;
    public string Ergebnis => (Enum.TryParse<Aktion>(E.Aktion, out var a) ? Klartext.Aktionen[a] : E.Aktion) + (E.Vorschau ? " (Vorschau)" : "");
    public string Regel => E.RegelName ?? "";

    /// <summary>SQLite speichert UTC (datetime('now')); angezeigt wird Ortszeit.</summary>
    public static string Lokal(string utc) =>
        DateTime.TryParse(utc, out var z) ? DateTime.SpecifyKind(z, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm") : utc;
}

/// <summary>Protokoll: zuerst der letzte Lauf, ältere Einträge auf Wunsch in 500er-Schritten; Export als CSV.</summary>
public sealed class ProtokollView : UserControl
{
    const int Schritt = 500;
    readonly DataGrid _tabelle = new();
    readonly ObservableCollection<ProtokollZeile> _zeilen = [];
    readonly TextBlock _kopf = UiHelfer.Hinweis("");
    readonly Button _aeltere;
    bool _keineAelteren;

    public ProtokollView()
    {
        var oben = new StackPanel();
        oben.Children.Add(UiHelfer.Titel("Protokoll"));
        if (!App.Einstellungen.Wahrheit("protokoll.aktiv"))
        {
            var warn = UiHelfer.Hinweis("Das Protokoll ist in den Einstellungen ausgeschaltet. Neue Läufe werden nicht aufgezeichnet. Wir halten das Protokoll für die Nachvollziehbarkeit bei eventuellen Fehlern für sehr wichtig.");
            warn.Foreground = UiHelfer.Pinsel("Warnung");
            oben.Children.Add(warn);
        }
        oben.Children.Add(_kopf);
        oben.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Als CSV speichern …", (_, _) => Exportieren()),
            UiHelfer.Knopf("Protokoll leeren", (_, _) => Leeren(), true)));
        foreach (var (kopf, feld, breite) in new[] { ("Zeit", "Zeit", 130.0), ("Absender", "Absender", 210.0), ("Betreff", "Betreff", 280.0), ("Einordnung", "Einordnung", 120.0), ("Ergebnis", "Ergebnis", 200.0), ("Regel", "Regel", 200.0) })
            _tabelle.Columns.Add(new DataGridTextColumn { Header = kopf, Binding = new Binding(feld), Width = new DataGridLength(breite, DataGridLengthUnitType.Star), MinWidth = 60 });
        _tabelle.ItemsSource = _zeilen;

        _aeltere = UiHelfer.Knopf($"Ältere Einträge laden (je {Schritt})", (_, _) => AeltereLaden(), true);
        _aeltere.ToolTip = "Holt die nächsten älteren Einträge ans Ende der Liste.";
        var unten = UiHelfer.Leiste(_aeltere);
        var d = new DockPanel();
        DockPanel.SetDock(oben, Dock.Top);
        DockPanel.SetDock(unten, Dock.Bottom);
        d.Children.Add(oben); d.Children.Add(unten); d.Children.Add(_tabelle);
        Content = d;
        Laden();
    }

    void Laden()
    {
        _zeilen.Clear();
        _keineAelteren = false;
        var lauf = App.Protokoll.LetzterLauf();
        if (lauf is null)
        {
            // Keine Läufe (z. B. Einträge aus 0.10.0 ohne Lauf): die neuesten Einträge zeigen
            foreach (var e in App.Protokoll.Neueste(Schritt)) _zeilen.Add(new ProtokollZeile(e));
            _kopf.Text = _zeilen.Count == 0 ? "Noch keine Einträge. Starte auf der Übersicht einen Probelauf." : "Die neuesten Einträge.";
        }
        else
        {
            foreach (var e in App.Protokoll.EintraegeDesLaufs(lauf.Id)) _zeilen.Add(new ProtokollZeile(e));
            _kopf.Text = $"Letzter Lauf: {lauf.Art} vom {ProtokollZeile.Lokal(lauf.Beginn)}, {lauf.Anzahl} Mails. Ältere Einträge lädst du mit dem Button unter der Liste nach.";
        }
        Knopfstand();
    }

    void AeltereLaden()
    {
        var vor = _zeilen.Count == 0 ? long.MaxValue : _zeilen.Min(z => z.E.Id);
        var neu = App.Protokoll.Aeltere(vor, Schritt);
        foreach (var e in neu) _zeilen.Add(new ProtokollZeile(e));
        _keineAelteren = neu.Count < Schritt;
        Knopfstand();
        if (neu.Count > 0) _tabelle.ScrollIntoView(_zeilen[^neu.Count]);
    }

    void Knopfstand()
    {
        var vor = _zeilen.Count == 0 ? long.MaxValue : _zeilen.Min(z => z.E.Id);
        _keineAelteren = _keineAelteren || App.Protokoll.Aeltere(vor, 1).Count == 0;
        _aeltere.IsEnabled = !_keineAelteren;
        _aeltere.Content = _keineAelteren ? "Keine älteren Einträge" : $"Ältere Einträge laden (je {Schritt})";
    }

    void Leeren()
    {
        if (!UiHelfer.Frage("Alle Protokolleinträge löschen?\n\nDie Mails selbst bleiben unverändert. Danach lässt sich nicht mehr nachvollziehen, wie Multinado bisher eingeordnet hat.", "Protokoll leeren", "Abbrechen")) return;
        App.Protokoll.Leeren();
        Laden();
    }

    void Exportieren()
    {
        var dlg = new SaveFileDialog { Filter = "CSV-Datei (*.csv)|*.csv", FileName = $"Multinado-Protokoll-{DateTime.Now:yyyy-MM-dd}.csv" };
        if (dlg.ShowDialog(App.Hauptfenster) != true) return;
        try { CsvExport.Protokoll(App.Protokoll.Neueste(int.MaxValue), dlg.FileName); UiHelfer.Info("Das Protokoll wurde gespeichert."); }
        catch (Exception ex) { UiHelfer.Fehler("Speichern fehlgeschlagen: " + ex.Message); }
    }
}
