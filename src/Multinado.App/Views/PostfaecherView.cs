using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Multinado.Data;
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
        oben.Children.Add(UiHelfer.Hinweis("Hier legst du die E-Mail-Konten an, die Multinado sichten soll. Passwörter werden verschlüsselt nur auf diesem PC gespeichert."));
        oben.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Neues Postfach …", (_, _) => Bearbeiten(new Konto())),
            UiHelfer.Knopf("Bearbeiten …", (_, _) => { if (_tabelle.SelectedItem is Konto k) Bearbeiten(k); }, true),
            UiHelfer.Knopf("Löschen", (_, _) => Loeschen(), true)));
        foreach (var (kopf, feld, breite) in new[] { ("Name", "Name", 160.0), ("E-Mail-Adresse", "Adresse", 220.0), ("IMAP-Server", "ImapServer", 200.0) })
            _tabelle.Columns.Add(new DataGridTextColumn { Header = kopf, Binding = new Binding(feld), Width = new DataGridLength(breite, DataGridLengthUnitType.Star), MinWidth = 60 });
        _tabelle.Columns.Add(new DataGridCheckBoxColumn { Header = "Aktiv", Binding = new Binding("Aktiv") { Mode = BindingMode.OneWay }, Width = new DataGridLength(70) });
        _tabelle.Columns.Add(new DataGridCheckBoxColumn { Header = "Nur Vorschau", Binding = new Binding("Vorschau") { Mode = BindingMode.OneWay }, Width = new DataGridLength(110) });
        _tabelle.MouseDoubleClick += (_, _) => { if (_tabelle.SelectedItem is Konto k) Bearbeiten(k); };
        var d = new DockPanel();
        DockPanel.SetDock(oben, Dock.Top);
        d.Children.Add(oben); d.Children.Add(_tabelle);
        Content = d;
        Laden();
    }

    void Laden() => _tabelle.ItemsSource = App.Konten.Alle();

    void Loeschen()
    {
        if (_tabelle.SelectedItem is not Konto k) return;
        if (!UiHelfer.Frage($"Postfach „{k.Name}“ aus Multinado entfernen?\n\nDas Postfach beim Anbieter und die Mails darin bleiben unverändert. Nur die Einstellungen in Multinado werden gelöscht.")) return;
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
        var vorschau = new CheckBox { Content = "Nur Vorschau (nichts verschieben oder löschen)", IsChecked = true, IsEnabled = false };
        var ergebnis = UiHelfer.Hinweis("");
        adresse.LostFocus += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(benutzer.Text)) benutzer.Text = adresse.Text.Trim();
            if (string.IsNullOrWhiteSpace(server.Text) && Anbieter.Vorschlag(adresse.Text) is { } v) { server.Text = v.Server; port.Text = v.Port.ToString(); }
            if (string.IsNullOrWhiteSpace(name.Text)) name.Text = adresse.Text.Trim();
        };

        var g = UiHelfer.Formular();
        UiHelfer.Zeile(g, "Name", name, "Frei wählbare Bezeichnung, z. B. „Privat“ oder „Büro“. Erscheint in Listen und im Protokoll.");
        UiHelfer.Zeile(g, "E-Mail-Adresse", adresse, "Die Adresse des Postfachs. Bei bekannten Anbietern trägt Multinado den Server danach selbst ein.");
        UiHelfer.Zeile(g, "IMAP-Server", server, "Steht in der Hilfe deines Mail-Anbieters, z. B. imap.gmx.net oder imap.gmail.com.");
        UiHelfer.Zeile(g, "Port", port, "Fast immer 993 für verschlüsselte Verbindungen.");
        UiHelfer.Zeile(g, "", ssl, "Multinado verbindet sich immer verschlüsselt. Ohne Verschlüsselung könnten Passwort und Mails mitgelesen werden. Port 993 nutzt SSL/TLS, Port 143 STARTTLS.");
        UiHelfer.Zeile(g, "Benutzername", benutzer, "Meist die vollständige E-Mail-Adresse.");
        UiHelfer.Zeile(g, "Passwort", passwort, k.PasswortGeschuetzt is null
            ? "Bei vielen Anbietern (Gmail, GMX, Web.de, Yahoo) ist ein eigenes App-Passwort nötig. Es wird verschlüsselt nur auf diesem PC gespeichert."
            : "Leer lassen, um das gespeicherte Passwort zu behalten.");
        UiHelfer.Zeile(g, "", aktiv, "Ausgeschaltete Postfächer werden beim Probelauf übersprungen.");
        UiHelfer.Zeile(g, "", vorschau, "In dieser Beta-Version arbeitet Multinado immer nur in der Vorschau. Das Verschieben und Löschen auf dem Server folgt in einer späteren Version.");

        var p = new StackPanel();
        p.Children.Add(g);
        Window? fenster = null;
        Konto Zusammenbauen()
        {
            if (!int.TryParse(port.Text.Trim(), out var portNr)) throw new ArgumentException("Der Port muss eine Zahl sein.");
            return new Konto
            {
                Id = k.Id, Name = name.Text, Adresse = adresse.Text, ImapServer = server.Text, ImapPort = portNr, Ssl = ssl.IsChecked == true,
                Benutzer = benutzer.Text, Aktiv = aktiv.IsChecked == true, Vorschau = true, PapierkorbOrdner = k.PapierkorbOrdner,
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
            try { App.Konten.Speichern(Zusammenbauen()); fenster!.DialogResult = true; }
            catch (Exception ex) when (ex is ArgumentException or System.Security.Cryptography.CryptographicException) { ergebnis.Text = ex.Message; ergebnis.Foreground = UiHelfer.Pinsel("Fehler"); }
        });
        p.Children.Add(UiHelfer.Leiste(speichern, testen, UiHelfer.Knopf("Abbrechen", (_, _) => fenster!.DialogResult = false, true)));
        p.Children.Add(ergebnis);
        fenster = UiHelfer.Dialog(k.Id == 0 ? "Neues Postfach" : "Postfach bearbeiten", UiHelfer.Rollbar(p), 640, 640);
        if (fenster.ShowDialog() == true) Laden();
    }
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
