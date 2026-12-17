using System.Windows;
using System.Windows.Controls;
using Multinado.Data;

namespace Multinado.App.Views;

/// <summary>Alle Einstellungen aus der Datenbank, nach Gruppen. Ja/Nein und feste Auswahlen als ComboBox.</summary>
public sealed class EinstellungenView : UserControl
{
    readonly List<(Einstellung E, Func<string> Wert)> _felder = [];
    readonly TextBlock _meldung = UiHelfer.Hinweis("");

    public EinstellungenView()
    {
        var p = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        p.Children.Add(UiHelfer.Titel("Einstellungen"));
        p.Children.Add(UiHelfer.Hinweis("Fahre mit der Maus über eine Einstellung, um eine Erklärung zu sehen."));
        foreach (var gruppe in App.Einstellungen.Alle().GroupBy(e => e.Gruppe))
        {
            p.Children.Add(UiHelfer.Abschnitt(gruppe.Key));
            var g = UiHelfer.Formular();
            foreach (var e in gruppe)
            {
                FrameworkElement feld;
                Func<string> wert;
                switch (e.Typ)
                {
                    case "wahrheit":
                        var cj = UiHelfer.Auswahl(["Ja", "Nein"], e.Wert == "1" ? "Ja" : "Nein");
                        feld = cj; wert = () => cj.SelectedItem as string ?? "Nein";
                        break;
                    case "auswahl":
                        var ca = UiHelfer.Auswahl((e.Auswahl ?? "").Split('|'), e.Wert);
                        feld = ca; wert = () => ca.SelectedItem as string ?? e.Wert;
                        break;
                    default:
                        var tb = new TextBox { Text = e.Wert, Width = e.Typ == "ganzzahl" ? 110 : double.NaN, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 110 };
                        feld = tb; wert = () => tb.Text;
                        break;
                }
                UiHelfer.Zeile(g, e.Bezeichnung, feld, e.Hilfe);
                _felder.Add((e, wert));
            }
            p.Children.Add(g);
        }
        p.Children.Add(UiHelfer.Leiste(UiHelfer.Knopf("Speichern", (_, _) => Speichern())));
        p.Children.Add(_meldung);
        Content = UiHelfer.Rollbar(p);
    }

    void Speichern()
    {
        try
        {
            var neu = _felder.Select(f => (f.E, Wert: EinstellungenRepository.Normalisieren(f.E, f.Wert()))).ToList();
            foreach (var (e, w) in neu.Where(x => x.Wert != x.E.Wert)) App.Einstellungen.Schreiben(e.Schluessel, w);
            _meldung.Text = "Gespeichert.";
            _meldung.Foreground = UiHelfer.Pinsel("Akzent");
            if (neu.Any(x => x.E.Schluessel == "ki.anbieter" && x.Wert != "Keine KI"))
                _meldung.Text += " Hinweis: Die KI-Anbindung folgt in einer späteren Version; bis dahin arbeiten nur die Regeln.";
            if (neu.Any(x => x.E.Schluessel == "start.mit_windows" && x.Wert == "1"))
                _meldung.Text += " Hinweis: Der Start mit Windows folgt in einer späteren Version.";
        }
        catch (ArgumentException ex) { _meldung.Text = ex.Message; _meldung.Foreground = UiHelfer.Pinsel("Fehler"); }
    }
}
