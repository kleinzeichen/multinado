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
    public string Zeit => DateTime.TryParse(E.Zeit, out var z) ? DateTime.SpecifyKind(z, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm") : E.Zeit;
    public string Absender => E.Absender;
    public string Betreff => E.Betreff;
    public string Einordnung => Enum.TryParse<Kategorie>(E.Kategorie, out var k) ? Klartext.Kategorien[k].Split(" – ")[0] : E.Kategorie;
    public string Ergebnis => (Enum.TryParse<Aktion>(E.Aktion, out var a) ? Klartext.Aktionen[a] : E.Aktion) + (E.Vorschau ? " (Vorschau)" : "");
    public string Regel => E.RegelName ?? "";
}

/// <summary>Protokoll aller Einordnungen; Export als CSV.</summary>
public sealed class ProtokollView : UserControl
{
    readonly DataGrid _tabelle = new();

    public ProtokollView()
    {
        var oben = new StackPanel();
        oben.Children.Add(UiHelfer.Titel("Protokoll"));
        oben.Children.Add(UiHelfer.Hinweis("Hier steht, wie Multinado jede angesehene Mail eingeordnet hat. Gezeigt werden die neuesten 500 Einträge."));
        oben.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Als CSV speichern …", (_, _) => Exportieren()),
            UiHelfer.Knopf("Protokoll leeren", (_, _) => { if (UiHelfer.Frage("Alle Protokolleinträge löschen? Die Mails selbst bleiben unverändert.")) { App.Protokoll.Leeren(); Laden(); } }, true)));
        foreach (var (kopf, feld, breite) in new[] { ("Zeit", "Zeit", 130.0), ("Absender", "Absender", 210.0), ("Betreff", "Betreff", 280.0), ("Einordnung", "Einordnung", 120.0), ("Ergebnis", "Ergebnis", 200.0), ("Regel", "Regel", 200.0) })
            _tabelle.Columns.Add(new DataGridTextColumn { Header = kopf, Binding = new Binding(feld), Width = new DataGridLength(breite, DataGridLengthUnitType.Star), MinWidth = 60 });
        var d = new DockPanel();
        DockPanel.SetDock(oben, Dock.Top);
        d.Children.Add(oben); d.Children.Add(_tabelle);
        Content = d;
        Laden();
    }

    void Laden() => _tabelle.ItemsSource = App.Protokoll.Neueste().Select(e => new ProtokollZeile(e)).ToList();

    void Exportieren()
    {
        var dlg = new SaveFileDialog { Filter = "CSV-Datei (*.csv)|*.csv", FileName = $"Multinado-Protokoll-{DateTime.Now:yyyy-MM-dd}.csv" };
        if (dlg.ShowDialog(App.Hauptfenster) != true) return;
        try { CsvExport.Protokoll(App.Protokoll.Neueste(100000), dlg.FileName); }
        catch (Exception ex) { UiHelfer.Fehler("Speichern fehlgeschlagen: " + ex.Message); }
    }
}
