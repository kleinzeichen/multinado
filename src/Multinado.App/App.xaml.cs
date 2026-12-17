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
    public static Window? Hauptfenster { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        FensterDesignInstallieren();
        try
        {
            Bootstrap = BootstrapSettings.Laden();
            Db = new Datenbank(Bootstrap.WirksamerDbPfad);
            Db.Initialisieren();
            Einstellungen = new EinstellungenRepository(Db);
            Konten = new KontenRepository(Db);
            Regeln = new RegelnRepository(Db);
            Protokoll = new ProtokollRepository(Db);
            var splash = new SplashFenster();
            splash.Show();
            var haupt = new MainWindow();
            Hauptfenster = haupt; MainWindow = haupt;
            haupt.Show();
            splash.Topmost = true;
            splash.Starten();
            if (e.Args.Contains("--selbsttest")) Selbsttest.Starten();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Start fehlgeschlagen:\n\n{ex.Message}", Produkt.Name, MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    /// <summary>Gemeinsames Aussehen aller Fenster: Hintergrund, Schrift, Programm-Icon.</summary>
    static void FensterDesignInstallieren()
    {
        var iconUri = new Uri("pack://application:,,,/Assets/Multinado.ico");
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, _) =>
        {
            if (s is not Window w || w is SplashFenster) return;
            if (w.ReadLocalValue(Window.BackgroundProperty) == DependencyProperty.UnsetValue && Current.TryFindResource("Seite") is Brush b) w.Background = b;
            if (w.ReadLocalValue(Control.ForegroundProperty) == DependencyProperty.UnsetValue && Current.TryFindResource("Text") is Brush t) w.Foreground = t;
            if (w.ReadLocalValue(Control.FontFamilyProperty) == DependencyProperty.UnsetValue) w.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            if (w.ReadLocalValue(Control.FontSizeProperty) == DependencyProperty.UnsetValue) w.FontSize = 14;
            if (w.Icon is null) { try { w.Icon = BitmapFrame.Create(iconUri); } catch { } }
        }));
    }
}
