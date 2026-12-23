using System.Windows.Controls;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Multinado.App;

/// <summary>
/// Entwickler-Selbsttest (Startparameter --selbsttest): baut jede Seite einmal auf, öffnet Hilfe,
/// Impressum und Datenschutz und schreibt das Ergebnis nach %APPDATA%\Multinado\selbsttest.txt.
/// </summary>
internal static class Selbsttest
{
    /// <summary>Entwickler-Abruftest (--abruftest): führt einen normalen Abruf aller aktiven Postfächer aus (bei Postfächern im Aufräum-Modus samt Aufräumen und KI) und schreibt Dauer und Mengen nach abruftest.txt.</summary>
    public static async void AbrufTesten()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var log = new System.Text.StringBuilder($"Abruftest {Produkt.Version} {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
        Abrufdienst.StatusGeaendert += () => log.AppendLine($"{sw.Elapsed:mm\\:ss} {Abrufdienst.Status}");
        await Abrufdienst.StartenAsync();
        var t = System.Diagnostics.Stopwatch.StartNew();
        var mails = App.Mails.Alle();
        var ent = Auswertung.Erstellen(mails);
        log.AppendLine($"Laden+Bewerten von {mails.Count} Mails: {t.ElapsedMilliseconds} ms");
        foreach (var g in ent.GroupBy(e => e.Einordnung.Kategorie.Name + " / " + e.Aktion).OrderByDescending(g => g.Count())) log.AppendLine($"  {g.Key}: {g.Count()}");
        try { File.WriteAllText(Path.Combine(BootstrapSettings.Ordner, "abruftest.txt"), log.ToString()); } catch { }
        Infobereich.Beenden(0);
    }

    static int s_bildNr;

    /// <summary>Nur für Entwickler (Umgebungsvariable MULTINADO_BILDER = Zielordner): Fenster als PNG ablegen, um das Layout zu prüfen.</summary>
    static void Bild(Window w)
    {
        if (Environment.GetEnvironmentVariable("MULTINADO_BILDER") is not { Length: > 0 } ordner || w.Content is not FrameworkElement inhalt) return;
        try
        {
            Directory.CreateDirectory(ordner);
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Max(1, inhalt.ActualWidth), (int)Math.Max(1, inhalt.ActualHeight), 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            bmp.Render(inhalt);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            using var f = File.Create(Path.Combine(ordner, $"{++s_bildNr:00}-{string.Concat((w.Title ?? "fenster").Where(char.IsLetterOrDigit))}.png"));
            enc.Save(f);
        }
        catch { }
    }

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
                z.Tick += (_, _) =>
                {
                    z.Stop();
                    foreach (var w in Application.Current.Windows.OfType<Window>().Where(w => w != App.Hauptfenster).ToList()) { Bild(w); w.Close(); }
                };
                z.Start();
            }
            void Pruefe(string name, Action a)
            {
                try { a(); erg.AppendLine(name + ": ok"); } catch (Exception ex) { erg.AppendLine(name + ": FEHLER " + ex.Message); }
            }
            foreach (var b in MainWindow.Bereiche)
                Pruefe("Seite " + b, () => { Schliesser(); new Window { Title = b, Content = MainWindow.Seite(b), Width = 1100, Height = 700, Owner = App.Hauptfenster }.ShowDialog(); });
            Pruefe("Hilfefenster", () =>
            {
                foreach (var thema in HilfeTexte.Themen) Views.HilfeFenster.Zeigen(thema);
                if (!Views.HilfeFenster.Offen) throw new InvalidOperationException("Hilfefenster nicht offen");
                Views.HilfeFenster.Schliessen();
            });
            Pruefe("Meldung", () => { Schliesser(); Views.Meldung.Zeigen("Test", "Selbsttest", Views.Meldung.Art.Warnung, "Häkchen", new TextBlock { Text = "Zusatz" }, 1, "OK", "Abbrechen"); });
            Pruefe("Absturz-Anonymisierung", () =>
            {
                var a = Absturzdienst.Anonymisieren("max@beispiel.de bei C:\\Users\\Max Mustermann\\Mein Ordner\\x.cs:Zeile 12\n   in " + AppContext.BaseDirectory + "a b.dll");
                if (a.Contains("max@") || a.Contains("Users") || a.Contains("Mustermann") || a.Contains("Ordner") || a.Contains(Environment.UserName)) throw new InvalidOperationException(a);
            });
            Pruefe("Impressum", () => { Schliesser(); Views.TextAnzeige.Fenster("Impressum", Produkt.Ressource("impressum.md")); });
            Pruefe("Datenschutz", () => { Schliesser(); Views.TextAnzeige.Fenster("Datenschutz", Produkt.Ressource("datenschutz.md")); });
            Pruefe("Versionsverlauf", () => { Schliesser(); Views.InfoView.Versionsverlauf(); });
            erg.AppendLine("Regeln: " + App.Regeln.Alle().Count + ", Einordnungen: " + App.Kategorien.Alle().Count + ", Einstellungen: " + App.Einstellungen.Alle().Count + ", Mails im Bestand: " + App.Mails.Alle().Count);
            erg.AppendLine("Datenbank: " + App.Db.Pfad + (App.Db.Pfad.StartsWith(BootstrapSettings.InstallOrdner + "\\", StringComparison.OrdinalIgnoreCase) ? " FEHLER (im Programmordner)" : " ok"));
            Pruefe("Bewertung des Bestands", () => Auswertung.Erstellen(App.Mails.Alle()));
            erg.AppendLine("Passwortschutz: " + (Passwortschutz.Lesen(Passwortschutz.Schuetzen("pruef")) == "pruef" ? "ok" : "FEHLER"));
            try { File.WriteAllText(Path.Combine(BootstrapSettings.Ordner, "selbsttest.txt"), erg.ToString()); } catch { }
            Infobereich.Beenden(0);
        };
        t.Start();
    }
}
