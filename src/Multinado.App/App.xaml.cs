using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Multinado.Data;

namespace Multinado.App;

public partial class App : Application
{
    public static BootstrapSettings Bootstrap { get; private set; } = null!;
    public static Datenbank Db { get; private set; } = null!;
    public static EinstellungenRepository Einstellungen { get; private set; } = null!;
    public static KontenRepository Konten { get; private set; } = null!;
    public static RegelnRepository Regeln { get; private set; } = null!;
    public static ProtokollRepository Protokoll { get; private set; } = null!;
    public static BildFreigabeRepository BildFreigaben { get; private set; } = null!;
    public static KategorienRepository Kategorien { get; private set; } = null!;
    public static MailRepository Mails { get; private set; } = null!;
    public static Window? Hauptfenster { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        FensterDesignInstallieren();
        Absturzdienst.Installieren(this);
        try
        {
            Bootstrap = BootstrapSettings.Laden();
            Db = new Datenbank(Bootstrap.WirksamerDbPfad);
            Db.Initialisieren(Produkt.Version);
            Einstellungen = new EinstellungenRepository(Db);
            Konten = new KontenRepository(Db);
            Regeln = new RegelnRepository(Db);
            Protokoll = new ProtokollRepository(Db);
            BildFreigaben = new BildFreigabeRepository(Db);
            Kategorien = new KategorienRepository(Db);
            Mails = new MailRepository(Db);
            var hintergrund = e.Args.Contains("--hintergrund");   // Start mit Windows: nur im Infobereich
            var haupt = new MainWindow();
            Hauptfenster = haupt; MainWindow = haupt;
            Infobereich.Einrichten(haupt);
            if (!hintergrund)
            {
                var splash = new SplashFenster();
                splash.Show();
                haupt.Show();
                splash.Topmost = true;
                splash.Starten();
            }
            Infobereich.AutostartAbgleichen(Einstellungen.Wahrheit("start.mit_windows"));
            if (e.Args.Contains("--selbsttest")) Selbsttest.Starten();
            else if (e.Args.Contains("--abruftest")) Selbsttest.AbrufTesten();
            else
            {
                _ = Absturzdienst.OffeneSendenAsync();
                if (!hintergrund) haupt.Dispatcher.BeginInvoke(Absturzdienst.AbgelegteAnbieten, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                if (Bootstrap.StartHinweis is { } hinweis)
                    haupt.Dispatcher.BeginInvoke(() => { Infobereich.Zeigen(haupt); Views.UiHelfer.Info(hinweis); }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            }
        }
        catch (Exception ex)
        {
            Views.Meldung.Zeigen(Produkt.Name, $"Multinado konnte nicht starten:\n\n{ex.Message}", Views.Meldung.Art.Fehler, "Beenden");
            Infobereich.Beenden(1);
        }
    }

    /// <summary>Gemeinsames Aussehen aller Fenster: Hintergrund, Schrift, Programm-Icon.</summary>
    static void FensterDesignInstallieren()
    {
        var iconUri = new Uri("pack://application:,,,/Assets/Multinado.ico");
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, _) =>
        {
            if (s is not Window w || w is SplashFenster || !w.Dispatcher.CheckAccess() || w.Dispatcher != Current.Dispatcher) return;
            if (w.ReadLocalValue(Window.BackgroundProperty) == DependencyProperty.UnsetValue && Current.TryFindResource("Seite") is Brush b) w.Background = b;
            if (w.ReadLocalValue(Control.ForegroundProperty) == DependencyProperty.UnsetValue && Current.TryFindResource("Text") is Brush t) w.Foreground = t;
            if (w.ReadLocalValue(Control.FontFamilyProperty) == DependencyProperty.UnsetValue) w.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            if (w.ReadLocalValue(Control.FontSizeProperty) == DependencyProperty.UnsetValue) w.FontSize = 14;
            if (w.Icon is null) { try { w.Icon = BitmapFrame.Create(iconUri); } catch { } }
        }));
    }
}
