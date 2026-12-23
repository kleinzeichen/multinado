using System.Windows;
using System.Windows.Controls;
using Multinado.Data;

namespace Multinado.App.Views;

/// <summary>
/// Alle Einstellungen aus der Datenbank, nach Gruppen. Ja/Nein und feste Auswahlen als ComboBox, geheime Werte als
/// Passwortfeld (verschlüsselt gespeichert). KI-Felder erscheinen nur, wenn sie zum gewählten Anbieter passen.
/// </summary>
public sealed class EinstellungenView : UserControl
{
    readonly List<(Einstellung E, Func<string?> Wert)> _felder = [];
    readonly Dictionary<string, (TextBlock Beschriftung, FrameworkElement Feld)> _zeilen = [];
    readonly TextBlock _meldung = UiHelfer.Hinweis("");
    ComboBox? _kiAnbieter;

    public EinstellungenView()
    {
        var p = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        p.Children.Add(UiHelfer.Titel("Einstellungen"));
        p.Children.Add(UiHelfer.Hinweis("Fahre mit der Maus über eine Einstellung, um ihre Erklärung zu sehen. Alle Erklärungen auf einen Blick zeigt die Hilfe (Button „?“ oben rechts oder F1)."));
        Grid.SetIsSharedSizeScope(p, true);
        string[] reihe = ["Abruf", "Fristen", "Start", "KI", "Protokoll", "Absturzberichte"];
        foreach (var gruppe in App.Einstellungen.Alle().GroupBy(e => e.Gruppe).OrderBy(gr => Array.IndexOf(reihe, gr.Key) is var i && i < 0 ? 99 : i))
        {
            p.Children.Add(UiHelfer.Abschnitt(gruppe.Key));
            var g = UiHelfer.Formular();
            foreach (var e in gruppe)
            {
                FrameworkElement feld;
                Func<string?> wert;
                switch (e.Typ)
                {
                    case "wahrheit":
                        var cj = UiHelfer.Auswahl(["Ja", "Nein"], e.Wert == "1" ? "Ja" : "Nein");
                        feld = cj; wert = () => cj.SelectedItem as string ?? "Nein";
                        break;
                    case "auswahl":
                        var ca = UiHelfer.Auswahl((e.Auswahl ?? "").Split('|'), e.Wert);
                        feld = ca; wert = () => ca.SelectedItem as string ?? e.Wert;
                        if (e.Schluessel == "ki.anbieter") { _kiAnbieter = ca; ca.SelectionChanged += (_, _) => KiFelderZeigen(); }
                        break;
                    case "geheim":
                        var pb = new PasswordBox { MinWidth = 260, HorizontalAlignment = HorizontalAlignment.Left };
                        if (e.Wert.Length > 0) pb.ToolTip = "Ein Schlüssel ist gespeichert. Leer lassen, um ihn zu behalten.";
                        feld = pb;
                        // null = unverändert lassen
                        wert = () => pb.Password.Length == 0 ? null : Convert.ToBase64String(Passwortschutz.Schuetzen(pb.Password.Trim()));
                        break;
                    default:
                        var tb = new TextBox { Text = e.Wert, Width = e.Typ == "ganzzahl" ? 110 : double.NaN, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = e.Typ == "ganzzahl" ? 110 : 260 };
                        feld = tb; wert = () => tb.Text.Trim();
                        break;
                }
                var beschriftung = UiHelfer.Zeile(g, e.Bezeichnung + (e.Typ == "geheim" && e.Wert.Length > 0 ? " (gespeichert)" : ""), feld, e.Hilfe);
                _zeilen[e.Schluessel] = (beschriftung, feld);
                _felder.Add((e, wert));
            }
            p.Children.Add(g);
        }
        p.Children.Add(UiHelfer.Leiste(UiHelfer.Knopf("Speichern", (_, _) => Speichern())));
        p.Children.Add(_meldung);
        p.Children.Add(Speicherort());
        Content = UiHelfer.Rollbar(p);
        KiFelderZeigen();
    }

    /// <summary>Datenordner anzeigen und verlegen (Blaupause Talerwabe).</summary>
    static UIElement Speicherort()
    {
        var sp = new StackPanel();
        sp.Children.Add(UiHelfer.Abschnitt("Speicherort"));
        sp.Children.Add(UiHelfer.Hinweis("Hier liegen die Datenbank von Multinado (Postfächer, Regeln, Einordnungen, eingelesener Bestand, Protokoll) und die Fehlerprotokolle. " +
            "Standard ist der Ordner „Multinado-Daten“ deines Windows-Benutzers, getrennt vom Programmordner, damit Updates und eine Deinstallation die Daten nicht berühren. " +
            "Nicht geeignet sind Netzlaufwerke und Cloud-Ordner (OneDrive, Dropbox, Google Drive): Deine Mails sollen nicht in eine Cloud."));
        var pfad = new TextBox { Text = App.Bootstrap.DatenWurzel, IsReadOnly = true, MinWidth = 300, HorizontalAlignment = HorizontalAlignment.Stretch };
        sp.Children.Add(pfad);
        sp.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Datenordner ändern …", (_, _) => Waehlen(), true),
            UiHelfer.Knopf("Im Explorer öffnen", (_, _) =>
            {
                try { System.Diagnostics.Process.Start("explorer.exe", App.Bootstrap.DatenWurzel); } catch (Exception ex) { UiHelfer.Fehler(ex.Message); }
            }, true)));
        return sp;
    }

    static void Waehlen()
    {
        if (Abrufdienst.Laeuft) { UiHelfer.Info("Gerade läuft ein Abruf. Halte ihn auf der Übersicht an oder warte, bis er fertig ist, und verlege den Datenordner danach."); return; }
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = "Neuen Datenordner wählen (am besten einen leeren Ordner)", InitialDirectory = App.Bootstrap.DatenWurzel };
        if (dlg.ShowDialog(App.Hauptfenster) != true) return;
        var ziel = dlg.FolderName;
        if (BootstrapSettings.ImProgrammordner(ziel)) { UiHelfer.Info("Der Programmordner wird beim Deinstallieren gelöscht. Bitte wähle einen anderen Ordner."); return; }
        if (Datenordner.Warnung(ziel) is { } w && !UiHelfer.Frage(w + "\n\nTrotzdem dorthin verlegen?", "Trotzdem verlegen", "Abbrechen")) return;
        if (Datenordner.Vorhanden(ziel))
        {
            if (!UiHelfer.Frage($"Im Ordner\n{ziel}\nliegt schon eine Multinado-Datenbank.\n\nMöchtest du diese vorhandene Datenbank verwenden? Es wird nichts kopiert und nichts überschrieben; deine jetzige Datenbank bleibt unverändert liegen. Multinado startet danach neu.",
                "Vorhandene verwenden", "Abbrechen")) return;
            Datenordner.Uebernehmen(ziel);
        }
        else
        {
            if (!UiHelfer.Frage($"Daten nach\n{ziel}\nverlegen?\n\nDie Datenbank wird kopiert und geprüft. Der alte Ordner bleibt unverändert; lösche ihn erst, wenn alles funktioniert. Multinado startet danach neu.",
                "Verlegen", "Abbrechen")) return;
            if (Datenordner.Verlegen(ziel) is { } fehler) { UiHelfer.Fehler("Die Daten konnten nicht verlegt werden. Es wurde nichts geändert.\n\n" + fehler); return; }
        }
        UiHelfer.Info("Erledigt. Multinado startet jetzt neu und arbeitet danach mit dem neuen Datenordner.");
        Neustart();
    }

    internal static void Neustart()
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!, "--neustart") { UseShellExecute = false }); } catch { }
        Infobereich.Beenden();
    }

    /// <summary>API-Schlüssel nur für Cloud-Anbieter, Adresse nur für Ollama, Modell bei jeder KI.</summary>
    void KiFelderZeigen()
    {
        var anbieter = _kiAnbieter?.SelectedItem as string ?? "Keine KI";
        var lokal = anbieter.StartsWith("Lokale", StringComparison.Ordinal);
        Sichtbar("ki.api_schluessel", anbieter != "Keine KI" && !lokal);
        Sichtbar("ki.ollama_adresse", lokal);
        Sichtbar("ki.modell", anbieter != "Keine KI");
    }

    void Sichtbar(string schluessel, bool ja)
    {
        if (!_zeilen.TryGetValue(schluessel, out var z)) return;
        z.Beschriftung.Visibility = z.Feld.Visibility = ja ? Visibility.Visible : Visibility.Collapsed;
    }

    void Speichern()
    {
        try
        {
            var neu = _felder.Select(f => (f.E, Wert: f.Wert())).Where(x => x.Wert is not null)
                .Select(x => (x.E, Wert: EinstellungenRepository.Normalisieren(x.E, x.Wert!))).ToList();
            var protokollAus = neu.Any(x => x.E.Schluessel == "protokoll.aktiv" && x.Wert == "0" && x.E.Wert != "0");
            if (protokollAus && Meldung.Zeigen("Protokoll ausschalten?",
                    "Ohne Protokoll lässt sich später nicht mehr nachvollziehen, warum eine Mail im Papierkorb gelandet ist oder welche Regel gegriffen hat. " +
                    "Für die Suche nach Fehlern ist das Protokoll sehr wichtig.\n\nWirklich ausschalten?",
                    Meldung.Art.Warnung, null, null, 1, "Ausschalten", "Eingeschaltet lassen").Button != 0)
            {
                neu = [.. neu.Where(x => x.E.Schluessel != "protokoll.aktiv")];
                if (_zeilen.TryGetValue("protokoll.aktiv", out var z) && z.Feld is ComboBox cb) cb.SelectedItem = "Ja";
            }
            foreach (var (e, w) in neu.Where(x => x.Wert != x.E.Wert)) App.Einstellungen.Schreiben(e.Schluessel, w);
            foreach (var (e, _) in neu.Where(x => x.E.Typ == "geheim"))
                if (_zeilen.TryGetValue(e.Schluessel, out var gz) && gz.Feld is PasswordBox box)
                {
                    box.Clear();
                    box.ToolTip = "Ein Schlüssel ist gespeichert. Leer lassen, um ihn zu behalten.";
                    gz.Beschriftung.Text = e.Bezeichnung + " (gespeichert)";
                }
            _meldung.Text = "Gespeichert.";
            _meldung.Foreground = UiHelfer.Pinsel("Akzent");
            if (neu.Any(x => x.E.Schluessel == "ki.anbieter" && x.Wert != "Keine KI"))
                _meldung.Text += " Hinweis: Die KI-Anbindung folgt in einer späteren Version; bis dahin arbeiten nur die Regeln.";
            if (neu.Any(x => x.E.Schluessel == "start.mit_windows") && Infobereich.AutostartAbgleichen(App.Einstellungen.Wahrheit("start.mit_windows")) is { } fehler)
                _meldung.Text += " Der Start mit Windows konnte nicht eingetragen werden: " + fehler;
            for (var i = 0; i < _felder.Count; i++)
                if (neu.FirstOrDefault(x => x.E.Schluessel == _felder[i].E.Schluessel) is { E: not null } n) _felder[i] = (_felder[i].E with { Wert = n.Wert }, _felder[i].Wert);
        }
        catch (ArgumentException ex) { _meldung.Text = ex.Message; _meldung.Foreground = UiHelfer.Pinsel("Fehler"); }
    }
}
