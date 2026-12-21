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

    public static void Zeigen(MailInhalt m, string einordnung, string regel)
    {
        var g = UiHelfer.Formular();
        void W(string k, string v) => UiHelfer.Zeile(g, k, new TextBox { Text = v, IsReadOnly = true, BorderThickness = new Thickness(0), Background = Brushes.Transparent, TextWrapping = TextWrapping.Wrap });
        W("Von", m.Von);
        W("An", m.An);
        W("Datum", m.Datum.LocalDateTime.ToString("dd.MM.yyyy HH:mm"));
        W("Betreff", m.Betreff);
        W("Einordnung", einordnung + (regel.Length > 0 ? $" (Regel „{regel}“)" : " (keine Regel passt)"));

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
                var ordner = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Produkt.Name, "webview2");
                var umgebung = await CoreWebView2Environment.CreateAsync(null, ordner);
                await web.EnsureCoreWebView2Async(umgebung);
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

        var unten = UiHelfer.Leiste(UiHelfer.Knopf("Schließen", (_, _) => fenster!.Close()), bilder, entziehen);
        var d = new DockPanel();
        DockPanel.SetDock(g, Dock.Top); DockPanel.SetDock(hinweis, Dock.Top); DockPanel.SetDock(unten, Dock.Bottom);
        d.Children.Add(g); d.Children.Add(hinweis); d.Children.Add(unten); d.Children.Add(flaeche);
        fenster = UiHelfer.Dialog(string.IsNullOrWhiteSpace(m.Betreff) ? "Mail" : m.Betreff, d, 860, 780, hilfeThema: "Übersicht");
        fenster.ResizeMode = ResizeMode.CanResize;
        fenster.Closed += (_, _) => web?.Dispose();
        fenster.ShowDialog();
    }
}
