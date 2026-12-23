using System.Windows;
using System.Windows.Controls;
using Multinado.App.Views;
using Velopack;
using Velopack.Sources;

namespace Multinado.App;

public partial class MainWindow : Window
{
    public static readonly string[] Bereiche = ["Übersicht", "Postfächer", "Regeln", "Einordnungen", "Protokoll", "Einstellungen", "Hilfe", "Info"];

    UpdateManager? _updates;
    UpdateInfo? _updateInfo;

    public MainWindow()
    {
        InitializeComponent();
        Width = App.Bootstrap.FensterBreite;
        Height = App.Bootstrap.FensterHoehe;
        MarkeOben.Content = UiHelfer.Marke(44);
        VersionText.Text = $"{Produkt.Name} {Produkt.Version} · {Produkt.Zusatz}";
        PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.F1) { HilfeButton_Click(this, new RoutedEventArgs()); e.Handled = true; } };
        Navigation.ItemsSource = Bereiche;
        var start = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("--bereich=", StringComparison.Ordinal))?[10..];
        Navigation.SelectedIndex = Math.Max(0, Array.IndexOf(Bereiche, start));
        Closing += (_, _) =>
        {
            if (WindowState != WindowState.Normal) return;
            App.Bootstrap.FensterBreite = Width; App.Bootstrap.FensterHoehe = Height;
            try { App.Bootstrap.Speichern(); } catch { }
        };
        Loaded += async (_, _) => await UpdatePruefenAsync();
        var updateTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromHours(4) };
        updateTimer.Tick += async (_, _) => await UpdatePruefenAsync();
        updateTimer.Start();
        Closed += (_, _) => HilfeFenster.Schliessen();
        // Automatischer Abruf: kurz nach dem Start, danach im eingestellten Abstand
        var abrufTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        var naechster = DateTime.Now.AddSeconds(3);
        abrufTimer.Tick += async (_, _) =>
        {
            if (DateTime.Now < naechster || Abrufdienst.Laeuft) return;
            naechster = DateTime.Now.AddMinutes(Math.Max(1, App.Einstellungen.Ganzzahl("abruf.intervall_minuten")));
            if (App.Konten.Alle().Any(k => k.Aktiv)) await Abrufdienst.StartenAsync();
        };
        if (!Environment.GetCommandLineArgs().Any(a => a is "--selbsttest" or "--abruftest")) abrufTimer.Start();
        ModusAktualisieren();
        Abrufdienst.StatusGeaendert += ModusAktualisieren;
    }

    public void Anzeigen(string bereich) => Navigation.SelectedItem = bereich;

    public object? AktuelleSeite => Inhalt.Content;

    public static UIElement Seite(string name) => name switch
    {
        "Übersicht" => new UebersichtView(),
        "Postfächer" => new PostfaecherView(),
        "Regeln" => new RegelnView(),
        "Einordnungen" => new EinordnungenView(),
        "Protokoll" => new ProtokollView(),
        "Einstellungen" => new EinstellungenView(),
        "Hilfe" => new HilfeView(),
        "Info" => new InfoView(),
        _ => new TextBlock { Text = name },
    };

    void Navigation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        Inhalt.Content = Seite(Navigation.SelectedItem as string ?? "Übersicht");
        ModusAktualisieren();
    }

    /// <summary>Zeile unten in der Seitenleiste: ob Multinado auf dem Mailserver etwas verändert.</summary>
    public void ModusAktualisieren()
    {
        var n = App.Konten.Alle().Count(k => k.Aktiv && !k.Vorschau);
        ModusText.Text = n == 0
            ? "Beta · Alle Postfächer stehen auf „Nur Vorschau“: Multinado verändert auf dem Mailserver nichts."
            : $"Beta · {(n == 1 ? "1 Postfach räumt" : $"{n} Postfächer räumen")} auf: Multinado verschiebt dort Mails in den Multinado-Papierkorb und löscht sie nach Frist.";
    }

    void HilfeButton_Click(object sender, RoutedEventArgs e)
    {
        var seite = Navigation.SelectedItem as string ?? "Übersicht";
        HilfeFenster.Zeigen(HilfeTexte.Themen.Contains(seite) ? seite : "Übersicht");
    }

    void VersionText_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => InfoView.Versionsverlauf();

    /// <summary>
    /// Prüft auf eine neue Version. Automatisch beim Start und alle 4 Stunden; <paramref name="manuell"/> (Button auf der Info-Seite)
    /// meldet auch „aktuell“ und Fehler per Dialog. Gefundenes Update: Hinweis unten rechts und Rückfrage.
    /// </summary>
    public async Task UpdatePruefenAsync(bool manuell = false)
    {
        var url = App.Bootstrap.WirksameUpdateUrl;
        if (url.Equals("aus", StringComparison.OrdinalIgnoreCase))
        {
            UpdateText.Text = "Update-Prüfung ist ausgeschaltet.";
            if (manuell) UiHelfer.Info("Die Update-Prüfung ist in der Datei bootstrap.json ausgeschaltet.");
            return;
        }
        if (!Produkt.DomainFestgelegt && string.IsNullOrWhiteSpace(App.Bootstrap.UpdateUrl))
        {
            if (manuell) UiHelfer.Info("Für diese Version ist noch keine Update-Adresse hinterlegt.");
            return;
        }
        if (_laedt)
        {
            if (manuell) UiHelfer.Info("Ein Update wird gerade geladen. Den Fortschritt siehst du unten rechts.");
            return;
        }
        try
        {
            _updates ??= new UpdateManager(new SimpleWebSource(url));
            if (!_updates.IsInstalled)
            {
                if (manuell) UiHelfer.Info("Diese Programmkopie wurde nicht über das Setup installiert (Entwicklerversion). Updates sind nur für die installierte Version möglich.");
                return;
            }
            UpdateText.Text = "Suche nach Updates …";
            _updateInfo = await _updates.CheckForUpdatesAsync();
            if (_updateInfo is null)
            {
                UpdateText.Text = "Programm ist aktuell.";
                if (manuell) UiHelfer.Info($"{Produkt.Name} {Produkt.Version} ist die neueste Version.");
                return;
            }
            var neu = _updateInfo.TargetFullRelease.Version;
            UpdateText.Text = $"Neue Version {neu} verfügbar";
            UpdateButton.Visibility = Visibility.Visible;
            if (_gefragt && !manuell) return;   // automatisch nur einmal je Programmstart fragen
            _gefragt = true;
            if (UiHelfer.Frage($"Es gibt eine neue Version von {Produkt.Name}: {neu}.\n\nJetzt installieren? Der Fortschritt erscheint unten rechts, danach startet das Programm neu.\n\nWas sich geändert hat, zeigt nach dem Neustart die Info-Seite unter „Versionsverlauf“.", "Jetzt installieren", "Später"))
                await InstallierenAsync();
        }
        catch (Exception ex)
        {
            UpdateText.Text = "Update-Prüfung nicht möglich";
            UpdateText.ToolTip = ex.Message;
            if (manuell) UiHelfer.Fehler("Die Update-Prüfung ist fehlgeschlagen. Bitte die Internetverbindung prüfen.\n\n" + ex.Message);
        }
    }

    bool _gefragt, _laedt;

    async void UpdateButton_Click(object sender, RoutedEventArgs e) => await InstallierenAsync();

    async Task InstallierenAsync()
    {
        if (_updates is null || _updateInfo is null || _laedt) return;
        _laedt = true;
        UpdateButton.Visibility = Visibility.Collapsed;
        UpdateFortschritt.Value = 0;
        UpdateFortschritt.Visibility = Visibility.Visible;
        UpdateText.Text = "Update wird geladen …";
        try
        {
            await _updates.DownloadUpdatesAsync(_updateInfo, p => Dispatcher.BeginInvoke(() =>
            {
                UpdateFortschritt.Value = p;
                UpdateText.Text = $"Update wird geladen … {p} %";
            }));
            UpdateText.Text = "Update wird installiert, Multinado startet neu …";
            Infobereich.Entsorgen();
            _updates.ApplyUpdatesAndRestart(_updateInfo);
        }
        catch (Exception ex)
        {
            Infobereich.Zeigen(this);   // das Symbol ist schon entfernt: Fenster sichtbar lassen, sonst liefe Multinado unsichtbar weiter
            UpdateText.Text = "Update fehlgeschlagen";
            UpdateText.ToolTip = ex.Message;
            UpdateFortschritt.Visibility = Visibility.Collapsed;
            UpdateButton.Visibility = Visibility.Visible;
            UiHelfer.Fehler("Das Update konnte nicht installiert werden. Du kannst es später über den Button unten rechts erneut versuchen.\n\n" + ex.Message);
        }
        finally { _laedt = false; }
    }
}
