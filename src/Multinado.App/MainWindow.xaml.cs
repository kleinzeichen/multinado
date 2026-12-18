using System.Windows;
using System.Windows.Controls;
using Multinado.App.Views;
using Velopack;
using Velopack.Sources;

namespace Multinado.App;

public partial class MainWindow : Window
{
    public static readonly string[] Bereiche = ["Übersicht", "Postfächer", "Regeln", "Protokoll", "Einstellungen", "Hilfe", "Info"];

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
        Closed += (_, _) => HilfeFenster.Schliessen();
    }

    public void Anzeigen(string bereich) => Navigation.SelectedItem = bereich;

    public static UIElement Seite(string name) => name switch
    {
        "Übersicht" => new UebersichtView(),
        "Postfächer" => new PostfaecherView(),
        "Regeln" => new RegelnView(),
        "Protokoll" => new ProtokollView(),
        "Einstellungen" => new EinstellungenView(),
        "Hilfe" => new HilfeView(),
        "Info" => new InfoView(),
        _ => new TextBlock { Text = name },
    };

    void Navigation_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        Inhalt.Content = Seite(Navigation.SelectedItem as string ?? "Übersicht");

    void HilfeButton_Click(object sender, RoutedEventArgs e)
    {
        var seite = Navigation.SelectedItem as string ?? "Übersicht";
        HilfeFenster.Zeigen(HilfeTexte.Themen.Contains(seite) ? seite : "Übersicht");
    }

    void VersionText_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => InfoView.Versionsverlauf();

    async Task UpdatePruefenAsync()
    {
        var url = App.Bootstrap.WirksameUpdateUrl;
        if (url.Equals("aus", StringComparison.OrdinalIgnoreCase)) { UpdateText.Text = "Update-Prüfung ist ausgeschaltet."; return; }
        if (!Produkt.DomainFestgelegt && string.IsNullOrWhiteSpace(App.Bootstrap.UpdateUrl)) return;
        try
        {
            _updates = new UpdateManager(new SimpleWebSource(url));
            if (!_updates.IsInstalled) return;
            _updateInfo = await _updates.CheckForUpdatesAsync();
            if (_updateInfo is null) { UpdateText.Text = "Programm ist aktuell."; return; }
            var neu = _updateInfo.TargetFullRelease.Version;
            UpdateText.Text = $"Update {neu} verfügbar";
            UpdateButton.Visibility = Visibility.Visible;
            if (UiHelfer.Frage($"Es gibt eine neue Version von {Produkt.Name}: {neu}.\n\nJetzt installieren? Das Programm startet danach neu.", "Update installieren", "Später"))
                UpdateButton_Click(UpdateButton, new RoutedEventArgs());
        }
        catch (Exception ex)
        {
            UpdateText.Text = "Update-Prüfung nicht möglich: " + ex.Message;
        }
    }

    async void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_updates is null || _updateInfo is null) return;
        UpdateButton.IsEnabled = false;
        UpdateText.Text = "Lade Update …";
        try
        {
            await _updates.DownloadUpdatesAsync(_updateInfo);
            _updates.ApplyUpdatesAndRestart(_updateInfo);
        }
        catch (Exception ex)
        {
            UpdateText.Text = "Update fehlgeschlagen: " + ex.Message;
            UpdateButton.IsEnabled = true;
        }
    }
}
