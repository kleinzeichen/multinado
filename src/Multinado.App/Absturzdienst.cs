using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Multinado.App.Views;

namespace Multinado.App;

/// <summary>
/// Fängt unerwartete Programmfehler ab, schreibt einen anonymisierten Bericht nach logs\absturz\ und fragt
/// (je nach Einstellung „Absturzberichte senden“), ob er an den Hersteller gehen soll. Ohne Zustimmung wird nichts gesendet.
/// </summary>
internal static partial class Absturzdienst
{
    public const string Fragen = "Jedes Mal fragen", Immer = "Immer ohne Nachfrage senden", Nie = "Nie senden";
    public static string Ordner => Path.Combine(App.Bootstrap?.DatenWurzel ?? BootstrapSettings.StandardDatenWurzel, "logs", "absturz");
    public static string Postausgang => Path.Combine(Ordner, "postausgang");
    static bool _dialogOffen;

    public static void Installieren(Application app)
    {
        app.DispatcherUnhandledException += (_, e) => { e.Handled = true; Melden(e.Exception); };
        TaskScheduler.UnobservedTaskException += (_, e) => { e.SetObserved(); Speichern(Bericht(e.Exception), Unangeboten); };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception ex) Speichern(Bericht(ex), Unangeboten); };
    }

    [GeneratedRegex(@"[\w.+-]+@[\w-]+\.[\w.-]+")] private static partial Regex MailMuster();
    // Pfad bis Zeilenende, bis „:Zeile/:line“, Anführungszeichen oder „ in “/„ bei “ (Pfade dürfen Leerzeichen enthalten)
    [GeneratedRegex(@"(?:[A-Za-z]:\\|\\\\)[^\r\n""'|<>]*?(?=:Zeile|:line|""|'|\r|\n| in | bei | at |$)", RegexOptions.Multiline)] private static partial Regex PfadMuster();

    /// <summary>Entfernt, soweit erkennbar, E-Mail-Adressen, Dateipfade sowie Benutzer- und Rechnernamen.</summary>
    public static string Anonymisieren(string s)
    {
        s = PfadMuster().Replace(MailMuster().Replace(s, "<adresse>"), "<pfad>");
        foreach (var name in new[] { Environment.UserName, Environment.MachineName })
            if (name.Length >= 3) s = Regex.Replace(s, Regex.Escape(name), "<name>", RegexOptions.IgnoreCase);
        return s;
    }

    public static string Bericht(Exception ex) => new StringBuilder()
        .AppendLine($"Produkt: {Produkt.Name} {Produkt.Version}")
        .AppendLine($"Zeit (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}")
        .AppendLine($"Windows: {Environment.OSVersion.Version}, .NET {Environment.Version}")
        .AppendLine()
        .AppendLine(Anonymisieren(ex.ToString()))
        .ToString();

    /// <summary>Fehler außerhalb der Oberfläche (Hintergrund, Hilfefenster, Prozessende): nur ablegen; beim nächsten Start wird nachgefragt.</summary>
    public static void Ablegen(Exception ex) { try { Speichern(Bericht(ex), Unangeboten); } catch { } }

    /// <summary>Vorsilbe für abgelegte Berichte, nach denen noch nicht gefragt wurde.</summary>
    const string Unangeboten = "offen-";

    static string? Speichern(string bericht, string vorsilbe = "")
    {
        try
        {
            Directory.CreateDirectory(Ordner);
            var datei = Path.Combine(Ordner, $"{vorsilbe}absturz-{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}"[..(vorsilbe.Length + 34)] + ".txt");
            File.WriteAllText(datei, bericht, Encoding.UTF8);
            return datei;
        }
        catch { return null; }
    }

    static string Modus()
    {
        try { return App.Einstellungen.Text("fehlerbericht.modus"); } catch { return Fragen; }
    }

    public static void Melden(Exception ex)
    {
        try { MeldenIntern(ex); }
        catch (Exception folge) { try { Speichern(Bericht(new AggregateException("Fehler beim Melden", ex, folge))); } catch { } }
    }

    static void MeldenIntern(Exception ex)
    {
        var bericht = Bericht(ex);
        var datei = Speichern(bericht);
        if (_dialogOffen) return;   // Folgefehler während der Abfrage nicht erneut fragen
        var modus = Modus();
        if (modus == Nie) return;
        var senden = modus == Immer;
        if (!senden)
        {
            _dialogOffen = true;
            try
            {
                var vorschau = new TextBox
                {
                    Text = bericht, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 150, FontSize = 12,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalContentAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 0, 10),
                };
                var antwort = Meldung.Zeigen($"{Produkt.Name} – Programmfehler",
                    "In Multinado ist ein unerwarteter Fehler aufgetreten. Das Programm versucht weiterzulaufen; speichere wichtige Eingaben und starte es im Zweifel neu.\n\n" +
                    "Darf ein anonymer Absturzbericht an den Hersteller gesendet werden? Er hilft, den Fehler zu beheben. So sieht er aus:",
                    Meldung.Art.Fehler, "Entscheidung merken (änderbar in den Einstellungen unter „Absturzberichte“)", vorschau,
                    1, "Bericht senden", "Nicht senden");
                senden = antwort.Button == 0;
                if (antwort.Haken && antwort.Button >= 0)
                    try { App.Einstellungen.Schreiben("fehlerbericht.modus", senden ? Immer : Nie); } catch { }
            }
            finally { _dialogOffen = false; }
        }
        if (senden && datei is not null) _ = SendenAsync(datei);
    }

    /// <summary>Legt den Bericht in den Postausgang und sendet ihn, sobald der Server des Herstellers feststeht.</summary>
    static async Task SendenAsync(string datei)
    {
        try
        {
            Directory.CreateDirectory(Postausgang);
            var ziel = Path.Combine(Postausgang, Path.GetFileName(datei));
            File.Copy(datei, ziel, true);
            await OffeneSendenAsync();
        }
        catch { }
    }

    static bool s_anbietend;

    /// <summary>
    /// Beim Start: Berichte, die nur abgelegt wurden, einmal anbieten (je nach Einstellung fragen, immer senden oder nie).
    /// Danach gelten sie als angeboten, egal wie entschieden wurde.
    /// </summary>
    public static void AbgelegteAnbieten()
    {
        if (s_anbietend || _dialogOffen) return;
        s_anbietend = true;
        try
        {
            if (!Directory.Exists(Ordner)) return;
            var offen = Directory.GetFiles(Ordner, Unangeboten + "*.txt").OrderBy(f => f).ToList();
            if (offen.Count == 0) return;
            var modus = Modus();
            var senden = modus == Immer;
            if (modus == Fragen)
            {
                var vorschau = new TextBox
                {
                    Text = File.ReadAllText(offen[^1]), IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 150, FontSize = 12,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalContentAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 0, 10),
                };
                var antwort = Meldung.Zeigen($"{Produkt.Name} – Fehler im Hintergrund",
                    (offen.Count == 1 ? "Seit dem letzten Start ist im Hintergrund ein Fehler aufgetreten." : $"Seit dem letzten Start sind im Hintergrund {offen.Count} Fehler aufgetreten.") +
                    " Darf ein anonymer Bericht an den Hersteller gesendet werden? So sieht " + (offen.Count == 1 ? "er" : "der neueste") + " aus:",
                    Meldung.Art.Frage, "Entscheidung merken (änderbar in den Einstellungen unter „Absturzberichte“)", vorschau, 1, "Senden", "Nicht senden");
                senden = antwort.Button == 0;
                if (antwort.Haken && antwort.Button >= 0)
                    try { App.Einstellungen.Schreiben("fehlerbericht.modus", senden ? Immer : Nie); } catch { }
            }
            foreach (var f in offen)
            {
                var angeboten = Path.Combine(Ordner, Path.GetFileName(f)[Unangeboten.Length..]);
                File.Move(f, angeboten, true);
                if (senden) { Directory.CreateDirectory(Postausgang); File.Copy(angeboten, Path.Combine(Postausgang, Path.GetFileName(angeboten)), true); }
            }
            if (senden) _ = OffeneSendenAsync();
        }
        catch { }
        finally { s_anbietend = false; }
    }

    public static async Task OffeneSendenAsync()
    {
        if (!Directory.Exists(Postausgang)) return;
        if (Modus() == Nie)
        {
            // Einwilligung widerrufen: noch nicht gesendete Berichte verwerfen
            foreach (var f in Directory.GetFiles(Postausgang, "*.txt")) try { File.Delete(f); } catch { }
            return;
        }
        if (!Produkt.DomainFestgelegt) return;
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        foreach (var f in Directory.GetFiles(Postausgang, "*.txt"))
        {
            try
            {
                var antwort = await http.PostAsync(Produkt.BasisUrl + "/api/fehler.php", new StringContent(File.ReadAllText(f), Encoding.UTF8, "text/plain"));
                if (antwort.IsSuccessStatusCode) File.Delete(f);
            }
            catch { return; }
        }
    }
}
