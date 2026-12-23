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
    // bis 0.10.2 wurden Namen der früheren festen Einordnungen gespeichert
    public string Einordnung => E.Kategorie switch { "Geschuetzt" => "Geschützt", "Unerwuenscht" => "Unerwünscht", "SpamVerdacht" => "Spam-Verdacht", "Normal" => "", _ => E.Kategorie };
    public string Ergebnis => !Enum.TryParse<Aktion>(E.Aktion, out var a) ? E.Aktion
        : !E.Vorschau && Klartext.Ausgefuehrt.TryGetValue(a, out var getan) ? getan
        : Klartext.Aktionen[a] + (E.Vorschau && a is Aktion.InPapierkorb or Aktion.Loeschen ? " (Vorschau)" : "");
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
    List<ProtokollZeile> _zeilen = [];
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
        _keineAelteren = false;
        var lauf = App.Protokoll.LetzterLauf();
        if (lauf is null)
        {
            // Keine Läufe (z. B. Einträge aus 0.10.0 ohne Lauf): die neuesten Einträge zeigen
            _zeilen = App.Protokoll.Neueste(Schritt).Select(e => new ProtokollZeile(e)).ToList();
            _kopf.Text = _zeilen.Count == 0 ? "Noch keine Einträge. Sie entstehen beim nächsten Abruf." : "Die neuesten Einträge.";
        }
        else
        {
            _zeilen = App.Protokoll.EintraegeDesLaufs(lauf.Id, Schritt).Select(e => new ProtokollZeile(e)).ToList();
            _kopf.Text = $"Letzter Lauf: {lauf.Art} vom {ProtokollZeile.Lokal(lauf.Beginn)}, {lauf.Anzahl:N0} Einträge" + (lauf.Anzahl > Schritt ? $", die neuesten {Schritt} werden gezeigt" : "") + ". Ältere Einträge lädst du mit dem Button unter der Liste nach.";
        }
        _tabelle.ItemsSource = _zeilen;
        Knopfstand();
    }

    void AeltereLaden()
    {
        var vor = _zeilen.Count == 0 ? long.MaxValue : _zeilen.Min(z => z.E.Id);
        var neu = App.Protokoll.Aeltere(vor, Schritt);
        _zeilen = [.. _zeilen, .. neu.Select(e => new ProtokollZeile(e))];
        var sortierung = _tabelle.Items.SortDescriptions.ToList();
        var richtung = _tabelle.Columns.Select(c => c.SortDirection).ToList();
        _tabelle.ItemsSource = _zeilen;
        foreach (var sd in sortierung) _tabelle.Items.SortDescriptions.Add(sd);
        for (var i = 0; i < richtung.Count; i++) _tabelle.Columns[i].SortDirection = richtung[i];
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
        // Während eines Abrufs schreibt Multinado in den laufenden Protokoll-Lauf; ihn jetzt zu löschen, ließe ausgeführte Aktionen unprotokolliert
        if (Abrufdienst.Laeuft) { UiHelfer.Info("Gerade läuft ein Abruf. Bitte warte, bis er fertig ist, oder halte ihn auf der Übersicht an, und leere das Protokoll dann."); return; }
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
