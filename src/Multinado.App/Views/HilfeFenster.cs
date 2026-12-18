using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Multinado.App.Views;

/// <summary>
/// Eigenständiges Hilfefenster mit Themenliste links. Läuft auf einem eigenen UI-Thread, damit es
/// auch dann bedienbar bleibt, wenn in Multinado ein Dialog offen ist; so kann man es neben die App schieben
/// und gleichzeitig lesen und eingeben. Es gibt höchstens ein Hilfefenster.
/// </summary>
internal static class HilfeFenster
{
    static Dispatcher? _dispatcher;
    static Window? _fenster;
    static ListBox? _themen;
    static readonly object Sperre = new();

    public static bool Offen => _fenster is not null;

    public static void Zeigen(string thema)
    {
        if (!HilfeTexte.Themen.Contains(thema)) thema = HilfeTexte.Themen[0];
        // Einstellungsfelder vorab auf dem Aufrufer-Thread lesen (DB-Zugriff ist thread-sicher, aber so bleibt der Hilfethread schlank)
        var einstellungen = App.Einstellungen.Alle().Select(e => (e.Gruppe, e.Bezeichnung, e.Hilfe)).ToList();
        lock (Sperre)
        {
            if (_dispatcher is not null) { _dispatcher.BeginInvoke(() => Auswaehlen(thema)); return; }
            var bereit = new ManualResetEventSlim();
            var t = new Thread(() =>
            {
                try
                {
                    var res = new ResourceDictionary { Source = new Uri("pack://application:,,,/Multinado;component/Themes/Modern.xaml") };
                    UiHelfer.ThreadRessourcen = res;
                    // Fehler im Hilfethread erreichen den Absturzdienst der App nicht: hier abfangen und nur ablegen.
                    Dispatcher.CurrentDispatcher.UnhandledException += (_, e) => { e.Handled = true; Absturzdienst.Ablegen(e.Exception); };
                    _dispatcher = Dispatcher.CurrentDispatcher;
                    Aufbauen(res, einstellungen);
                    Auswaehlen(thema);
                    _fenster!.Show();
                }
                catch (Exception ex)
                {
                    Absturzdienst.Ablegen(ex);
                    lock (Sperre) { _fenster = null; _themen = null; _dispatcher = null; }
                    bereit.Set();
                    return;
                }
                bereit.Set();
                Dispatcher.Run();
            }) { IsBackground = true, Name = "Hilfefenster" };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            bereit.Wait(TimeSpan.FromSeconds(10));
        }
    }

    public static void Schliessen()
    {
        var d = _dispatcher;
        if (d is null) return;
        d.Invoke(() => _fenster?.Close());
    }

    static void Aufbauen(ResourceDictionary res, List<(string Gruppe, string Bezeichnung, string Hilfe)> einstellungen)
    {
        var inhalt = new ContentControl { Margin = new Thickness(24, 18, 16, 18) };
        var liste = new ListBox { ItemsSource = HilfeTexte.Themen, Style = (Style)res["NavListe"], FontSize = 15, Margin = new Thickness(0, 8, 0, 0) };
        _themen = liste;
        liste.SelectionChanged += (_, _) =>
        {
            if (liste.SelectedItem is not string t) return;
            var p = TextAnzeige.Erzeugen(HilfeTexte.Seiten[t]);
            var felder = t == "Einstellungen"
                ? einstellungen.Select(e => ($"{e.Bezeichnung} ({e.Gruppe})", e.Hilfe)).ToList()
                : HilfeTexte.Felder.GetValueOrDefault(t)?.Select(f => (f.Feld, f.Text)).ToList();
            if (felder is { Count: > 0 })
            {
                p.Children.Add(UiHelfer.Abschnitt("Die Felder im Einzelnen"));
                foreach (var (feld, text) in felder)
                {
                    p.Children.Add(new TextBlock { Text = feld, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 2), TextWrapping = TextWrapping.Wrap });
                    p.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap });
                }
            }
            inhalt.Content = UiHelfer.Rollbar(p);
        };
        var marke = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 16, 8, 4) };
        var icon = new Image { Width = 30, Height = 30, Source = new BitmapImage(new Uri("pack://application:,,,/Assets/icon-48.png")), Margin = new Thickness(0, 0, 8, 0) };
        marke.Children.Add(icon);
        marke.Children.Add(new TextBlock { Text = "Hilfe", FontSize = 20, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Foreground = (Brush)res["Text"] });
        var links = new DockPanel();
        DockPanel.SetDock(marke, Dock.Top);
        links.Children.Add(marke); links.Children.Add(liste);
        var seite = new Border { Width = 210, Background = (Brush)res["Flaeche"], BorderBrush = (Brush)res["Rand"], BorderThickness = new Thickness(0, 0, 1, 0), Child = links };
        var wurzel = new DockPanel();
        DockPanel.SetDock(seite, Dock.Left);
        wurzel.Children.Add(seite); wurzel.Children.Add(inhalt);

        var arbeitsflaeche = SystemParameters.WorkArea;
        _fenster = new Window
        {
            Title = $"{Produkt.Name} – Hilfe", Width = 760, Height = Math.Min(760, arbeitsflaeche.Height - 40), Resources = res,
            Background = (Brush)res["Seite"], Foreground = (Brush)res["Text"], FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"), FontSize = 14,
            Left = Math.Max(arbeitsflaeche.Left, arbeitsflaeche.Right - 780), Top = arbeitsflaeche.Top + 20, Content = wurzel,
            Icon = BitmapFrame.Create(new Uri("pack://application:,,,/Assets/Multinado.ico")),
        };
        _fenster.Closed += (_, _) =>
        {
            lock (Sperre) { _fenster = null; _themen = null; _dispatcher = null; }
            Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
        };
    }

    static void Auswaehlen(string thema)
    {
        var (liste, fenster) = (_themen, _fenster);
        if (liste is null || fenster is null) return;
        liste.SelectedItem = thema;
        if (fenster.WindowState == WindowState.Minimized) fenster.WindowState = WindowState.Normal;
        fenster.Activate();
    }
}
