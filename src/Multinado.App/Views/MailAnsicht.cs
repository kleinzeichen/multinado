using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Multinado.Mail;

namespace Multinado.App.Views;

/// <summary>
/// Zeigt eine Mail standardmäßig als reinen Text: keine Bilder, keine Skripte, nichts wird nachgeladen.
/// Bilder nur nach Rückfrage mit Sicherheitshinweis, für diese Mail, diesen Absender oder diese Domain.
/// Auch dann laufen keine Skripte, und Links werden nicht geöffnet.
/// </summary>
internal static class MailAnsicht
{
    internal static readonly HashSet<string> Freemail = new(StringComparer.OrdinalIgnoreCase)
    {
        "gmail.com", "googlemail.com", "gmx.de", "gmx.net", "gmx.at", "gmx.ch", "web.de", "t-online.de", "outlook.com", "outlook.de", "hotmail.com", "hotmail.de",
        "live.com", "live.de", "yahoo.com", "yahoo.de", "icloud.com", "me.com", "aol.com", "freenet.de", "mail.de", "posteo.de", "mailbox.org", "proton.me", "protonmail.com", "arcor.de", "online.de",
    };

    const string MailAdresse = "https://mail.multinado.invalid/ansicht.html";

    /// <summary>„_“ würde in Buttons und Menüs als Zugriffstaste verschluckt.</summary>
    internal static string Maskiert(string t) => t.Replace("_", "__");

    const string Warnung = """
        Bilder in E-Mails werden meist erst beim Öffnen aus dem Internet geladen. Dabei erfährt der Absender in der Regel:
        • dass und wann du die Mail geöffnet hast,
        • deine ungefähre Internet-Adresse (und damit grob deinen Ort).
        So bestätigst du Werbeversendern und Betrügern, dass deine Adresse gelesen wird, und bekommst oft mehr unerwünschte Mails.

        Lade Bilder deshalb nur bei Absendern, denen du vertraust. Skripte bleiben auch dann ausgeschaltet, und Links werden nicht geöffnet.
        """;

    static string Groesse(long b) => b < 1024 ? $"{b} B" : b < 1024 * 1024 ? $"{b / 1024.0:0} KB" : $"{b / 1024.0 / 1024:0.0} MB";

    static bool Zeigen(Microsoft.Win32.CommonDialog d) => (UiHelfer.Besitzer() is { } b ? d.ShowDialog(b) : d.ShowDialog()) == true;

    /// <summary>Herkunftsmarke „aus dem Internet“ (wie beim Browser-Download): Windows und Office öffnen solche Dateien mit Schutzansicht bzw. SmartScreen.</summary>
    static void AusDemInternet(string datei)
    {
        try { File.WriteAllText(datei + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n"); } catch { }   // z. B. auf FAT32-Sticks nicht möglich
    }

    static void EmlSpeichern(MailInhalt m)
    {
        var name = ImapDienst.DateinameAusText($"{m.Datum.LocalDateTime:yyyy-MM-dd} {m.Betreff}", "Mail");
        var dlg = new Microsoft.Win32.SaveFileDialog { FileName = name + ".eml", Filter = "E-Mail (*.eml)|*.eml", AddExtension = true, DefaultExt = ".eml", Title = "Mail speichern" };
        if (!Zeigen(dlg)) return;
        try { File.WriteAllBytes(dlg.FileName, m.Roh); AusDemInternet(dlg.FileName); UiHelfer.Info($"Gespeichert: {dlg.FileName}"); }
        catch (Exception ex) { UiHelfer.Fehler("Die Mail konnte nicht gespeichert werden: " + ex.Message); }
    }

    static void AnhaengeSpeichern(MailInhalt m)
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = "Ordner für die Anhänge wählen" };
        if (!Zeigen(dlg)) return;
        var gespeichert = new List<string>();
        try
        {
            foreach (var (n, inhalt) in m.Anhaenge)
            {
                var datei = ImapDienst.Dateiname(n, "Anhang");
                var ziel = Path.Combine(dlg.FolderName, datei);
                for (var i = 2; File.Exists(ziel); i++)   // nie eine vorhandene Datei überschreiben
                    ziel = Path.Combine(dlg.FolderName, $"{Path.GetFileNameWithoutExtension(datei)} ({i}){Path.GetExtension(datei)}");
                File.WriteAllBytes(ziel, inhalt);
                AusDemInternet(ziel);
                gespeichert.Add(Path.GetFileName(ziel));
            }
            UiHelfer.Info($"{gespeichert.Count} Anhang/Anhänge gespeichert in {dlg.FolderName}:\n{string.Join("\n", gespeichert)}\n\nÖffne Anhänge nur, wenn du dem Absender vertraust.");
        }
        catch (Exception ex) { UiHelfer.Fehler("Nicht alle Anhänge konnten gespeichert werden: " + ex.Message); }
    }

    public static void Zeigen(MailInhalt m, string einordnung, string regel)
    {
        var g = UiHelfer.Formular();
        void W(string k, string v) => UiHelfer.Zeile(g, k, new TextBox { Text = v, IsReadOnly = true, BorderThickness = new Thickness(0), Background = Brushes.Transparent, TextWrapping = TextWrapping.Wrap });
        W("Von", m.Von);
        W("An", m.An);
        W("Datum", m.Datum.LocalDateTime.ToString("dd.MM.yyyy HH:mm"));
        W("Betreff", m.Betreff);
        W("Einordnung", einordnung + (regel.Length > 0 ? $" (Regel „{regel}“)" : " (keine Regel passt)"));
        if (m.Anhaenge.Count > 0) W("Anhänge", string.Join(", ", m.Anhaenge.Select(a => $"{a.Name} ({Groesse(a.Inhalt.Length)})")));

        var hinweis = UiHelfer.Hinweis("");
        var text = new TextBox
        {
            Text = m.Text.Length == 0 ? "(kein Text vorhanden)" : m.Text, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalContentAlignment = VerticalAlignment.Top, FontFamily = new FontFamily("Segoe UI"),
        };
        var flaeche = new Border { Child = text };
        Window? fenster = null;
        var bilder = UiHelfer.Knopf("Bilder anzeigen …", (_, _) => { }, true);
        var entziehen = UiHelfer.Knopf("Bilder für diesen Absender und seine Domain nicht mehr anzeigen", (_, _) => { }, true);
        bilder.Visibility = entziehen.Visibility = Visibility.Collapsed;

        WebView2? web = null;
        async Task HtmlZeigenAsync()
        {
            try
            {
                web = new WebView2();
                flaeche.Child = web;
                var ordner = Path.Combine(App.Bootstrap.DatenWurzel, "webview2");
                var umgebung = await CoreWebView2Environment.CreateAsync(null, ordner);
                var optionen = umgebung.CreateCoreWebView2ControllerOptions();
                optionen.IsInPrivateModeEnabled = true;   // kein dauerhafter Cache, keine Cookies: Bild-Server erkennen dich nicht über Mails hinweg wieder
                await web.EnsureCoreWebView2Async(umgebung, optionen);
                var core = web.CoreWebView2;
                var s = core.Settings;
                s.IsScriptEnabled = false; s.AreDefaultScriptDialogsEnabled = false; s.IsWebMessageEnabled = false;
                s.AreDevToolsEnabled = false; s.AreDefaultContextMenusEnabled = false; s.IsStatusBarEnabled = false;
                s.IsPasswordAutosaveEnabled = false; s.IsGeneralAutofillEnabled = false; s.IsReputationCheckingRequired = false;
                // Nur die Mail selbst (virtuelle Adresse) und Bilder dürfen geladen werden; Stylesheets, Schriften, Medien, Frames usw. nicht.
                core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
                core.WebResourceRequested += (_, e) =>
                {
                    if (e.Request.Uri.StartsWith(MailAdresse, StringComparison.Ordinal))
                    {
                        var html = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(m.Html!));
                        e.Response = umgebung.CreateWebResourceResponse(html, 200, "OK", "Content-Type: text/html; charset=utf-8\r\nContent-Security-Policy: default-src 'none'; img-src * data:; style-src 'unsafe-inline'");
                    }
                    else if (e.ResourceContext != CoreWebView2WebResourceContext.Image)
                        e.Response = umgebung.CreateWebResourceResponse(null, 403, "Blocked", "");
                };
                core.NavigationStarting += (_, e) => { if (e.Uri != MailAdresse) e.Cancel = true; };
                core.FrameNavigationStarting += (_, e) => e.Cancel = true;
                core.NewWindowRequested += (_, e) => e.Handled = true;
                core.DownloadStarting += (_, e) => e.Cancel = true;
                core.Navigate(MailAdresse);
                bilder.Visibility = Visibility.Collapsed;
                hinweis.Text = "Bilder werden angezeigt. Skripte sind ausgeschaltet, Links werden nicht geöffnet.";
            }
            catch (WebView2RuntimeNotFoundException)
            {
                flaeche.Child = text;
                hinweis.Text = "Die Ansicht mit Bildern braucht Microsoft Edge WebView2, das auf diesem PC fehlt. Es wird weiter nur der Text gezeigt.";
            }
            catch (Exception ex)
            {
                flaeche.Child = text;
                hinweis.Text = "Die Mail konnte nicht mit Bildern angezeigt werden. Es wird weiter nur der Text gezeigt.";
                Absturzdienst.Ablegen(ex);
            }
        }

        if (m.Html is null) hinweis.Text = "Die Mail enthält nur Text.";
        else if (m.Absender.Length > 0 && App.BildFreigaben.Erlaubt(m.Absender))
        {
            entziehen.Visibility = Visibility.Visible;
            _ = HtmlZeigenAsync();
        }
        else
        {
            hinweis.Text = "Angezeigt wird nur der Text. Bilder sind zu deinem Schutz ausgeblendet.";
            bilder.Visibility = Visibility.Visible;
        }

        bilder.Click += async (_, _) =>
        {
            var knoepfe = new List<string> { "Nur bei dieser Mail" };
            var arten = new List<string?> { null };   // parallel zu den Buttons: welche Freigabe gespeichert wird
            if (m.Absender.Length > 0) { knoepfe.Add($"Immer bei {Maskiert(m.Absender)}"); arten.Add("Absender"); }
            // Bei Freemail-Anbietern würde die Domain-Freigabe für Millionen fremder Absender gelten
            if (m.AbsenderDomain.Length > 0 && !Freemail.Contains(m.AbsenderDomain)) { knoepfe.Add($"Immer bei allen von {Maskiert(m.AbsenderDomain)}"); arten.Add("Domain"); }
            knoepfe.Add("Abbrechen");
            var wahl = Meldung.Zeigen("Bilder anzeigen?", Warnung, Meldung.Art.Frage, null, null, knoepfe.Count - 1, [.. knoepfe]).Button;
            if (wahl < 0 || wahl >= arten.Count) return;
            if (arten[wahl] == "Domain") App.BildFreigaben.Erlauben("Domain", m.AbsenderDomain);
            else if (arten[wahl] == "Absender") App.BildFreigaben.Erlauben("Absender", m.Absender);
            if (arten[wahl] is not null) entziehen.Visibility = Visibility.Visible;
            await HtmlZeigenAsync();
        };
        entziehen.Click += (_, _) =>
        {
            App.BildFreigaben.Entziehen(m.Absender);
            entziehen.Visibility = Visibility.Collapsed;
            UiHelfer.Info("Erledigt. Die Freigaben für diesen Absender und seine Domain sind entfernt. Bilder werden wieder nur nach Rückfrage gezeigt.");
        };

        var speichern = UiHelfer.Knopf("Mail speichern (.eml) …", (_, _) => EmlSpeichern(m), true);
        speichern.ToolTip = "Speichert die ganze Mail mit allen Anhängen als Datei, die jedes Mailprogramm öffnen kann (z. B. für Ablage oder Steuerberater).";
        var anhang = UiHelfer.Knopf("Anhänge speichern …", (_, _) => AnhaengeSpeichern(m), true);
        anhang.Visibility = m.Anhaenge.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        var unten = UiHelfer.Leiste(UiHelfer.Knopf("Schließen", (_, _) => fenster!.Close()), speichern, anhang, bilder, entziehen);
        var d = new DockPanel();
        DockPanel.SetDock(g, Dock.Top); DockPanel.SetDock(hinweis, Dock.Top); DockPanel.SetDock(unten, Dock.Bottom);
        d.Children.Add(g); d.Children.Add(hinweis); d.Children.Add(unten); d.Children.Add(flaeche);
        fenster = UiHelfer.Dialog(string.IsNullOrWhiteSpace(m.Betreff) ? "Mail" : m.Betreff, d, 860, 780, hilfeThema: "Übersicht");
        fenster.ResizeMode = ResizeMode.CanResize;
        fenster.Closed += (_, _) => web?.Dispose();
        fenster.ShowDialog();
    }
}
