using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Multinado.Data;
using Multinado.Domain;
using Multinado.Mail;

namespace Multinado.App.Views;

/// <summary>Liste der E-Mail-Konten: anlegen, bearbeiten, löschen.</summary>
public sealed class PostfaecherView : UserControl
{
    readonly DataGrid _tabelle = new();

    public PostfaecherView()
    {
        var oben = new StackPanel();
        oben.Children.Add(UiHelfer.Titel("Postfächer"));
        oben.Children.Add(UiHelfer.Hinweis("Hier legst du die E-Mail-Konten an, die Multinado sichten soll. Passwörter werden verschlüsselt nur auf diesem PC gespeichert. Doppelklick auf ein Postfach ruft nur dieses Postfach ab; Rechtsklick zeigt alle Möglichkeiten. Die Spalte „Eingelesen“ zeigt, wie weit Multinado den Bestand schon kennt."));
        oben.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Neues Postfach …", (_, _) => Bearbeiten(new Konto())),
            UiHelfer.Knopf("Abrufen", async (_, _) => { if (_tabelle.SelectedItem is KontoZeile { K: var k }) await AbrufenAsync(k); }, true),
            UiHelfer.Knopf("Bearbeiten …", (_, _) => { if (_tabelle.SelectedItem is KontoZeile { K: var k }) Bearbeiten(k); }, true),
            UiHelfer.Knopf("Löschen", (_, _) => Loeschen(), true)));
        foreach (var (kopf, feld, breite) in new[] { ("Name", "K.Name", 160.0), ("E-Mail-Adresse", "K.Adresse", 220.0), ("IMAP-Server", "K.ImapServer", 180.0), ("Eingelesen", "Eingelesen", 150.0), ("Letzter Abruf", "LetzterAbruf", 130.0) })
            _tabelle.Columns.Add(new DataGridTextColumn { Header = kopf, Binding = new Binding(feld), Width = new DataGridLength(breite, DataGridLengthUnitType.Star), MinWidth = 60 });
        _tabelle.Columns.Add(new DataGridCheckBoxColumn { Header = "Aktiv", Binding = new Binding("K.Aktiv") { Mode = BindingMode.OneWay }, Width = new DataGridLength(70) });
        _tabelle.Columns.Add(new DataGridTextColumn { Header = "Modus", Binding = new Binding("Modus"), Width = new DataGridLength(110) });
        _tabelle.Columns.Add(new DataGridTextColumn { Header = "Zustand", Binding = new Binding("Zustand"), Width = new DataGridLength(160, DataGridLengthUnitType.Star), MinWidth = 60 });
        _tabelle.MouseDoubleClick += async (_, e) => { if (e.OriginalSource is FrameworkElement { DataContext: KontoZeile { K: var k } }) await AbrufenAsync(k); };
        _tabelle.ContextMenu = new ContextMenu();   // ohne vorhandenes Menü löst WPF das Öffnen-Ereignis nicht aus
        _tabelle.ContextMenuOpening += (_, e) =>
        {
            if (e.OriginalSource is not FrameworkElement { DataContext: KontoZeile { K: var k } }) { e.Handled = true; return; }
            _tabelle.SelectedItem = (e.OriginalSource as FrameworkElement)?.DataContext;
            var m = new ContextMenu();
            var abrufen = new MenuItem { Header = "Nur dieses Postfach abrufen", FontWeight = FontWeights.SemiBold };
            abrufen.Click += async (_, _) => await AbrufenAsync(k);
            var bearbeiten = new MenuItem { Header = "Bearbeiten …" };
            bearbeiten.Click += (_, _) => Bearbeiten(k);
            var loeschen = new MenuItem { Header = "Löschen …" };
            loeschen.Click += (_, _) => Loeschen();
            m.Items.Add(abrufen); m.Items.Add(bearbeiten); m.Items.Add(new Separator()); m.Items.Add(loeschen);
            _tabelle.ContextMenu = m;
        };
        var d = new DockPanel();
        DockPanel.SetDock(oben, Dock.Top);
        d.Children.Add(oben); d.Children.Add(_tabelle);
        Content = d;
        Laden();
    }

    void Laden()
    {
        var f = App.Mails.Fortschritt();
        _tabelle.ItemsSource = App.Konten.Alle().Select(k => new KontoZeile(k, f.GetValueOrDefault(k.Id))).ToList();
    }

    /// <summary>Einzelabruf: wechselt zur Übersicht und startet dort den Abruf nur für dieses Postfach.</summary>
    static async Task AbrufenAsync(Konto k)
    {
        if (!k.Aktiv) { UiHelfer.Info($"Das Postfach „{k.Name}“ ist ausgeschaltet. Schalte unter „Bearbeiten“ den Haken „Postfach sichten“ ein, um es abzurufen."); return; }
        if (App.Hauptfenster is not MainWindow mw) return;
        mw.Anzeigen("Übersicht");
        if (!await Abrufdienst.StartenAsync(k.Id)) UiHelfer.Info("Es läuft bereits ein Abruf. Den Fortschritt siehst du auf der Übersicht. Starte den Abruf danach erneut.");
    }

    void Loeschen()
    {
        if (_tabelle.SelectedItem is not KontoZeile { K: var k }) return;
        if (!UiHelfer.Frage($"Postfach „{k.Name}“ aus Multinado entfernen?\n\nDas Postfach beim Anbieter und die Mails darin bleiben unverändert. Gelöscht werden nur die Einstellungen in Multinado und der eingelesene Bestand dieses Postfachs.")) return;
        App.Konten.Loeschen(k.Id);
        Laden();
    }

    void Bearbeiten(Konto k)
    {
        var name = new TextBox { Text = k.Name };
        var adresse = new TextBox { Text = k.Adresse };
        var server = new TextBox { Text = k.ImapServer };
        var port = new TextBox { Text = k.ImapPort.ToString(), Width = 90, HorizontalAlignment = HorizontalAlignment.Left };
        var ssl = new CheckBox { Content = "Verschlüsselte Verbindung (SSL/TLS)", IsChecked = true, IsEnabled = false };
        var benutzer = new TextBox { Text = k.Benutzer };
        var passwort = new PasswordBox();
        var aktiv = new CheckBox { Content = "Postfach sichten", IsChecked = k.Aktiv };
        var vorschau = new CheckBox { Content = "Nur Vorschau (nichts verschieben oder löschen)", IsChecked = k.Vorschau };
        var ergebnis = UiHelfer.Hinweis("");
        adresse.LostFocus += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(benutzer.Text)) benutzer.Text = adresse.Text.Trim();
            if (string.IsNullOrWhiteSpace(server.Text) && Anbieter.Vorschlag(adresse.Text) is { } v) { server.Text = v.Server; port.Text = v.Port.ToString(); }
            if (string.IsNullOrWhiteSpace(name.Text)) name.Text = adresse.Text.Trim();
        };

        var g = UiHelfer.Formular();
        const string T = "Postfach bearbeiten";
        UiHelfer.Zeile(g, T, "Name", name);
        UiHelfer.Zeile(g, T, "E-Mail-Adresse", adresse);
        UiHelfer.Zeile(g, T, "IMAP-Server", server);
        UiHelfer.Zeile(g, T, "Port", port);
        UiHelfer.Zeile(g, T, "Verschlüsselung", ssl);
        UiHelfer.Zeile(g, T, "Benutzername", benutzer);
        UiHelfer.Zeile(g, T, "Passwort", passwort);
        UiHelfer.Zeile(g, T, "Postfach sichten", aktiv, "");
        UiHelfer.Zeile(g, T, "Nur Vorschau", vorschau);


        var p = new StackPanel();
        p.Children.Add(g);
        p.Children.Add(UiHelfer.Erklaerung(T, ("Name", name), ("E-Mail-Adresse", adresse), ("IMAP-Server", server), ("Port", port), ("Benutzername", benutzer), ("Passwort", passwort), ("Postfach sichten", aktiv), ("Nur Vorschau", vorschau)));
        Window? fenster = null;
        Konto Zusammenbauen()
        {
            if (!int.TryParse(port.Text.Trim(), out var portNr)) throw new ArgumentException("Der Port muss eine Zahl sein.");
            return new Konto
            {
                Id = k.Id, Name = name.Text, Adresse = adresse.Text, ImapServer = server.Text, ImapPort = portNr, Ssl = ssl.IsChecked == true,
                Benutzer = benutzer.Text, Aktiv = aktiv.IsChecked == true, Vorschau = vorschau.IsChecked != false, PapierkorbOrdner = k.PapierkorbOrdner,
                PasswortGeschuetzt = passwort.Password.Length > 0 ? Passwortschutz.Schuetzen(passwort.Password) : k.PasswortGeschuetzt,
            };
        }
        var testen = UiHelfer.Knopf("Verbindung testen", async (s, _) =>
        {
            try
            {
                var neu = Zusammenbauen();
                var pw = passwort.Password.Length > 0 ? passwort.Password : Passwortschutz.Lesen(k.PasswortGeschuetzt);
                if (pw is null) { ergebnis.Text = "Bitte zuerst das Passwort eingeben."; return; }
                ((Button)s).IsEnabled = false;
                ergebnis.Text = "Verbinde …";
                var (ok, meldung) = await ImapDienst.TestenAsync(new ImapZugang(neu.ImapServer, neu.ImapPort, neu.Ssl, neu.Benutzer, pw));
                ergebnis.Text = meldung;
                ergebnis.Foreground = UiHelfer.Pinsel(ok ? "Akzent" : "Fehler");
            }
            catch (Exception ex) when (ex is ArgumentException or System.Security.Cryptography.CryptographicException) { ergebnis.Text = ex.Message; }
            finally { ((Button)s).IsEnabled = true; }
        }, true);
        var speichern = UiHelfer.Knopf("Speichern", (_, _) =>
        {
            try
            {
                var neu = Zusammenbauen();
                var anderesPostfach = k.Id != 0 && (!string.Equals(neu.ImapServer.Trim(), k.ImapServer, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(neu.Benutzer.Trim(), k.Benutzer, StringComparison.OrdinalIgnoreCase) || neu.ImapPort != k.ImapPort);
                if (anderesPostfach && Abrufdienst.Laeuft) { ergebnis.Text = "Gerade läuft ein Abruf. Bitte warte, bis er fertig ist, oder halte ihn auf der Übersicht an, und speichere dann."; return; }
                // Wechsel in den Aufräum-Modus, oder ein anderes Postfach (Server, Benutzer, Port) bei eingeschaltetem Aufräumen: immer bestätigen lassen
                if (App.Konten.Alle().Any(x => x.Id != k.Id && string.Equals(x.Name.Trim(), neu.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
                { ergebnis.Text = "Es gibt schon ein Postfach mit diesem Namen. Bitte wähle einen anderen Namen, damit du die Postfächer in der Übersicht unterscheiden kannst."; return; }
                if (!neu.Vorschau && (k.Vorschau || anderesPostfach) && !AufraeumenBestaetigen(k.Id == 0 || anderesPostfach ? null : k)) { vorschau.IsChecked = true; return; }
                App.Konten.Speichern(neu);
                // anderer Server oder Benutzer = anderes Postfach: eingelesenen Bestand verwerfen, er wird neu eingelesen
                if (anderesPostfach) App.Mails.KontoVergessen(k.Id);
                fenster!.DialogResult = true;
            }
            catch (Exception ex) when (ex is ArgumentException or System.Security.Cryptography.CryptographicException) { ergebnis.Text = ex.Message; ergebnis.Foreground = UiHelfer.Pinsel("Fehler"); }
        });
        p.Children.Add(UiHelfer.Leiste(speichern, testen, UiHelfer.Knopf("Abbrechen", (_, _) => fenster!.DialogResult = false, true)));
        p.Children.Add(ergebnis);
        fenster = UiHelfer.Dialog(k.Id == 0 ? "Neues Postfach" : "Postfach bearbeiten", UiHelfer.Rollbar(p), 640, 640, hilfeThema: T);
        if (fenster.ShowDialog() == true) { Laden(); (App.Hauptfenster as MainWindow)?.ModusAktualisieren(); }
    }

    /// <summary>Warnung, bevor ein Postfach vom Vorschau- in den Aufräum-Modus wechselt; nennt, was nach aktuellem Stand sofort geschähe.</summary>
    static bool AufraeumenBestaetigen(Konto? k)
    {
        var tage = App.Einstellungen.Ganzzahl("fristen.papierkorb_tage");
        var stand = "";
        if (k is not null)
        {
            var mails = App.Mails.Alle(k.Id);
            var ent = Auswertung.Erstellen(mails);
            int weg = ent.Count(e => e.Aktion == Aktion.InPapierkorb), loeschen = ent.Count(e => e.Aktion == Aktion.Loeschen);
            var (lokal, server) = App.Mails.Fortschritt().GetValueOrDefault(k.Id);
            stand = $"\n\nNach dem aktuellen Stand kämen beim nächsten Abruf {weg:N0} Mails in den Papierkorb" + (loeschen > 0 ? $" und {loeschen:N0} würden dort endgültig gelöscht" : "") + "." +
                (lokal < server ? $" Eingelesen sind erst {lokal:N0} von {server:N0} Mails; für den Rest gilt dasselbe, sobald er eingelesen ist." : "");
        }
        return Meldung.Zeigen("Aufräumen einschalten?",
            "Ab jetzt verschiebt Multinado in diesem Postfach bei jedem Abruf alle Mails, die nach deinen Regeln aufgeräumt werden, in den Ordner „Multinado-Papierkorb“ auf dem Mailserver. " +
            (tage > 0 ? $"Dort werden sie nach {tage} Tagen endgültig gelöscht. " : "Dort bleiben sie, bis du den Papierkorb leerst (automatisches Löschen ist in den Einstellungen ausgeschaltet). ") +
            "Bis dahin kannst du jede Mail per Rechtsklick in der Übersicht zurückholen. Geschützte und wichtige Mails werden nie automatisch verschoben." + stand +
            "\n\nPrüfe vorher in der Übersicht unter „Wird aufgeräumt“, ob die Regeln stimmen.",
            Meldung.Art.Warnung, null, null, 1, "Aufräumen einschalten", "Abbrechen").Button == 0;
    }
}

/// <summary>Postfach in Anzeigeform mit Einlesestand.</summary>
public sealed record KontoZeile(Konto K, (int Lokal, int Server) Stand)
{
    public string Eingelesen => Stand.Server == 0 ? "" : $"{Stand.Lokal:N0} von {Stand.Server:N0}";
    public string LetzterAbruf => K.LetzterAbruf?.LocalDateTime.ToString("dd.MM.yyyy HH:mm") ?? "";
    public string Modus => !K.Aktiv ? "ausgeschaltet" : K.Vorschau ? "nur Vorschau" : "räumt auf";
    public string Zustand => Abrufdienst.LetzteFehler.TryGetValue(K.Id, out var f) ? "Fehler: " + f : K.LetzterAbruf is null ? "" : "ok";
}

/// <summary>Bekannte Anbieter: IMAP-Server aus der Domain der Adresse ableiten.</summary>
public static class Anbieter
{
    static readonly Dictionary<string, (string Server, int Port)> Liste = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gmail.com"] = ("imap.gmail.com", 993), ["googlemail.com"] = ("imap.gmail.com", 993),
        ["gmx.de"] = ("imap.gmx.net", 993), ["gmx.net"] = ("imap.gmx.net", 993), ["gmx.at"] = ("imap.gmx.net", 993), ["gmx.ch"] = ("imap.gmx.net", 993),
        ["web.de"] = ("imap.web.de", 993), ["t-online.de"] = ("secureimap.t-online.de", 993),
        ["yahoo.com"] = ("imap.mail.yahoo.com", 993), ["yahoo.de"] = ("imap.mail.yahoo.com", 993),
        ["icloud.com"] = ("imap.mail.me.com", 993), ["me.com"] = ("imap.mail.me.com", 993),
        ["posteo.de"] = ("posteo.de", 993), ["mailbox.org"] = ("imap.mailbox.org", 993),
        ["freenet.de"] = ("mx.freenet.de", 993), ["ionos.de"] = ("imap.ionos.de", 993),
    };

    public static (string Server, int Port)? Vorschlag(string adresse)
    {
        var at = adresse.LastIndexOf('@');
        return at < 0 ? null : Liste.TryGetValue(adresse[(at + 1)..].Trim(), out var v) ? v : null;
    }
}
