using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Multinado.Domain;
using Multinado.Mail;

namespace Multinado.App.Views;

/// <summary>Eine Zeile im Ergebnis des Probelaufs.</summary>
public sealed record VorschauZeile(string Postfach, string Datum, string Absender, string Betreff, string Einordnung, string Ergebnis, string Regel);

/// <summary>Startseite: Probelauf über alle aktiven Postfächer, ohne auf dem Server etwas zu verändern.</summary>
public sealed class UebersichtView : UserControl
{
    readonly TextBlock _status = UiHelfer.Hinweis("");
    readonly DataGrid _tabelle = new() { MinHeight = 200 };
    readonly ComboBox _filter = UiHelfer.Auswahl(["Alle Mails", "Nur Wichtiges", "Nur Papierkorb-Kandidaten"], "Alle Mails");
    readonly Button _start;
    List<VorschauZeile> _zeilen = [];

    public UebersichtView()
    {
        var oben = new StackPanel();
        oben.Children.Add(UiHelfer.Titel("Übersicht"));
        var konten = App.Konten.Alle().Count(k => k.Aktiv);
        oben.Children.Add(UiHelfer.Hinweis(konten == 0
            ? "Noch kein Postfach eingerichtet. Lege unter „Postfächer“ dein erstes E-Mail-Konto an. Danach zeigt dir der Probelauf hier, wie Multinado deine Mails einordnen würde."
            : $"{konten} aktive(s) Postfach/Postfächer. Der Probelauf liest die neuesten Mails und zeigt, was Multinado damit tun würde. Auf dem Mailserver wird dabei nichts verändert."));
        _start = UiHelfer.Knopf("Probelauf starten", async (_, _) => await ProbelaufAsync());
        _start.IsEnabled = konten > 0;
        _filter.SelectionChanged += (_, _) => Filtern();
        _filter.ToolTip = "Blendet in der Tabelle nur einen Teil der Mails ein.";
        oben.Children.Add(UiHelfer.Leiste(_start, UiHelfer.Knopf("Postfächer …", (_, _) => (App.Hauptfenster as MainWindow)?.Anzeigen("Postfächer"), true), _filter));
        oben.Children.Add(_status);

        foreach (var (kopf, feld, breite) in new[] { ("Postfach", "Postfach", 110.0), ("Datum", "Datum", 120.0), ("Absender", "Absender", 200.0), ("Betreff", "Betreff", 280.0), ("Einordnung", "Einordnung", 120.0), ("Ergebnis", "Ergebnis", 170.0), ("Regel", "Regel", 200.0) })
            _tabelle.Columns.Add(new DataGridTextColumn { Header = kopf, Binding = new Binding(feld), Width = new DataGridLength(breite, DataGridLengthUnitType.Star), MinWidth = 60 });

        var d = new DockPanel { Margin = new Thickness(0, 0, 0, 0) };
        DockPanel.SetDock(oben, Dock.Top);
        d.Children.Add(oben); d.Children.Add(_tabelle);
        Content = d;
    }

    void Filtern()
    {
        _tabelle.ItemsSource = (_filter.SelectedItem as string) switch
        {
            "Nur Wichtiges" => _zeilen.Where(z => z.Ergebnis == Klartext.Aktionen[Aktion.Vorlegen]).ToList(),
            "Nur Papierkorb-Kandidaten" => _zeilen.Where(z => z.Ergebnis.StartsWith(Klartext.Aktionen[Aktion.InPapierkorb], StringComparison.Ordinal) || z.Ergebnis.StartsWith("Papierkorb ab", StringComparison.Ordinal)).ToList(),
            _ => _zeilen,
        };
    }

    async Task ProbelaufAsync()
    {
        _start.IsEnabled = false;
        _status.Text = "Probelauf läuft …";
        try { await AusfuehrenAsync(); }
        catch (Exception ex) { _status.Text = "Probelauf abgebrochen: " + ex.Message; }
        finally { _start.IsEnabled = true; }
    }

    async Task AusfuehrenAsync()
    {
        var zeilen = new List<VorschauZeile>();
        var meldungen = new List<string>();
        var regeln = App.Regeln.Alle();
        var frist = App.Einstellungen.Ganzzahl("fristen.newsletter_tage");
        var anzahl = Math.Clamp(App.Einstellungen.Ganzzahl("abruf.anzahl_mails"), 1, 2000);
        var jetzt = DateTimeOffset.Now;
        var protokollieren = App.Einstellungen.Wahrheit("protokoll.aktiv");
        long? lauf = protokollieren ? App.Protokoll.NeuerLauf() : null;
        foreach (var k in App.Konten.Alle().Where(k => k.Aktiv))
        {
            var pw = Passwortschutz.Lesen(k.PasswortGeschuetzt);
            if (pw is null) { meldungen.Add($"{k.Name}: kein Passwort gespeichert."); continue; }
            try
            {
                var mails = await ImapDienst.NeuesteLesenAsync(new ImapZugang(k.ImapServer, k.ImapPort, k.Ssl, k.Benutzer, pw), anzahl);
                foreach (var m in mails.OrderByDescending(x => x.Kopf.Datum))
                {
                    var e = Regelwerk.Entscheiden(m.Kopf, regeln, jetzt, frist);
                    if (protokollieren) App.Protokoll.Schreiben(lauf, k.Id, m.Kopf, e, vorschau: true);
                    var ergebnis = e.Aktion == Aktion.Abwarten && e.FaelligAm is { } f ? $"Papierkorb ab {f:dd.MM.yyyy}" : Klartext.Aktionen[e.Aktion];
                    zeilen.Add(new VorschauZeile(k.Name, m.Kopf.Datum.LocalDateTime.ToString("dd.MM.yyyy HH:mm"), m.Kopf.Absender, m.Kopf.Betreff,
                        e.Einordnung.Kategorie == Kategorie.Normal ? "Normal" : Klartext.Kategorien[e.Einordnung.Kategorie].Split(" – ")[0], ergebnis, e.Einordnung.Regel?.Name ?? ""));
                }
                meldungen.Add($"{k.Name}: {mails.Count} Mails angesehen.");
            }
            catch (Exception ex) { meldungen.Add($"{k.Name}: {ex.Message}"); }
        }
        _zeilen = zeilen;
        Filtern();
        var wichtig = zeilen.Count(z => z.Ergebnis == Klartext.Aktionen[Aktion.Vorlegen]);
        var weg = zeilen.Count(z => z.Ergebnis == Klartext.Aktionen[Aktion.InPapierkorb]);
        _status.Text = string.Join("  ", meldungen) + $"\nErgebnis: {wichtig} wichtig, {weg} würden jetzt in den Papierkorb verschoben. Es wurde nichts verändert.";
    }
}
