using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Multinado.App;

/// <summary>
/// Entwickler-Selbsttest (Startparameter --selbsttest): baut jede Seite einmal auf, öffnet Hilfe,
/// Impressum und Datenschutz und schreibt das Ergebnis nach %LOCALAPPDATA%\Multinado\selbsttest.txt.
/// </summary>
internal static class Selbsttest
{
    public static void Starten()
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            var erg = new System.Text.StringBuilder($"Selbsttest {Produkt.Version} {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
            void Schliesser()
            {
                var z = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
                z.Tick += (_, _) => { z.Stop(); foreach (var w in Application.Current.Windows.OfType<Window>().Where(w => w != App.Hauptfenster).ToList()) w.Close(); };
                z.Start();
            }
            void Pruefe(string name, Action a)
            {
                try { a(); erg.AppendLine(name + ": ok"); } catch (Exception ex) { erg.AppendLine(name + ": FEHLER " + ex.Message); }
            }
            foreach (var b in MainWindow.Bereiche)
                Pruefe("Seite " + b, () => { Schliesser(); new Window { Content = MainWindow.Seite(b), Width = 900, Height = 600, Owner = App.Hauptfenster }.ShowDialog(); });
            Pruefe("Hilfe", () => { Schliesser(); Views.HilfeView.Zeigen("Regeln"); });
            Pruefe("Impressum", () => { Schliesser(); Views.TextAnzeige.Fenster("Impressum", Produkt.Ressource("impressum.md")); });
            Pruefe("Datenschutz", () => { Schliesser(); Views.TextAnzeige.Fenster("Datenschutz", Produkt.Ressource("datenschutz.md")); });
            Pruefe("Versionsverlauf", () => { Schliesser(); Views.InfoView.Versionsverlauf(); });
            erg.AppendLine("Regeln: " + App.Regeln.Alle().Count + ", Einstellungen: " + App.Einstellungen.Alle().Count);
            erg.AppendLine("Passwortschutz: " + (Passwortschutz.Lesen(Passwortschutz.Schuetzen("pruef")) == "pruef" ? "ok" : "FEHLER"));
            try { File.WriteAllText(Path.Combine(BootstrapSettings.Ordner, "selbsttest.txt"), erg.ToString()); } catch { }
            Application.Current.Shutdown(0);
        };
        t.Start();
    }
}
