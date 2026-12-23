using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Multinado.App.Views;

/// <summary>Gemeinsame Bausteine der Oberfläche.</summary>
internal static class UiHelfer
{
    /// <summary>
    /// Designressourcen des aktuellen UI-Threads. Das Hilfefenster läuft auf einem eigenen Thread
    /// (damit es auch bedienbar bleibt, während ein Dialog offen ist) und setzt hier sein eigenes Exemplar.
    /// </summary>
    [ThreadStatic] public static ResourceDictionary? ThreadRessourcen;

    static object Ressource(string schluessel) =>
        ThreadRessourcen is { } r ? r[schluessel] : Application.Current.FindResource(schluessel);

    public static Brush Pinsel(string schluessel) => (Brush)Ressource(schluessel);

    /// <summary>Wortmarke: Programm-Icon plus „Multi“ (hell) „nado“ (Limette).</summary>
    public static FrameworkElement Marke(double hoehe)
    {
        var icon = new Image { Height = hoehe, Width = hoehe, Margin = new Thickness(0, 0, hoehe * 0.18, 0) };
        icon.Source = new BitmapImage(new Uri("pack://application:,,,/Assets/icon-256.png"));
        RenderOptions.SetBitmapScalingMode(icon, BitmapScalingMode.HighQuality);
        var text = new TextBlock { FontSize = hoehe * 0.5, FontWeight = FontWeights.Bold, FontStyle = FontStyles.Italic, VerticalAlignment = VerticalAlignment.Center };
        text.Inlines.Add(new Run("Multi") { Foreground = Brushes.White });
        text.Inlines.Add(new Run("nado") { Foreground = Pinsel("Akzent") });
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        p.Children.Add(icon); p.Children.Add(text);
        return p;
    }

    public static TextBlock Titel(string t) => new() { Text = t, FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6), TextWrapping = TextWrapping.Wrap };
    public static TextBlock Abschnitt(string t) => new() { Text = t, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Pinsel("PrimaerHell"), Margin = new Thickness(0, 16, 0, 6), TextWrapping = TextWrapping.Wrap };
    public static TextBlock Hinweis(string t) => new() { Text = t, TextWrapping = TextWrapping.Wrap, Foreground = Pinsel("TextGedaempft"), Margin = new Thickness(0, 0, 0, 10) };

    public static Button Knopf(string text, RoutedEventHandler klick, bool sekundaer = false)
    {
        var b = new Button { Content = text };
        if (sekundaer) b.Style = (Style)Ressource("ButtonSekundaer");
        b.Click += klick;
        return b;
    }

    /// <summary>Runder „?“-Button, der das Hilfefenster beim angegebenen Thema öffnet.</summary>
    public static Button HilfeKnopf(string thema)
    {
        var b = Knopf("?", (_, _) => HilfeFenster.Zeigen(thema));
        b.Width = 34; b.Height = 34; b.Padding = new Thickness(0); b.FontSize = 16; b.FontWeight = FontWeights.Bold;
        b.VerticalAlignment = VerticalAlignment.Top; b.Margin = new Thickness(12, 0, 0, 0);
        b.ToolTip = "Hilfe in einem eigenen Fenster öffnen (F1). Das Fenster kann neben Multinado geschoben werden.";
        return b;
    }

    /// <summary>Reihe von Buttons, die bei wenig Platz umbricht.</summary>
    public static WrapPanel Leiste(params UIElement[] elemente)
    {
        var w = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) };
        foreach (var e in elemente) w.Children.Add(e);
        return w;
    }

    public static Border Karte(UIElement inhalt) => new()
    {
        Background = Pinsel("Flaeche"), BorderBrush = Pinsel("Rand"), BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(16), Padding = new Thickness(20, 16, 20, 16), Margin = new Thickness(0, 0, 0, 12), Child = inhalt,
    };

    /// <summary>Formular mit Beschriftung links und Eingabe rechts; die Hover-Erklärung liegt auf Beschriftung und Eingabe.</summary>
    public static Grid Formular()
    {
        var g = new Grid { Margin = new Thickness(0, 4, 0, 4) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, SharedSizeGroup = "Beschriftung" });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 160 });
        return g;
    }

    /// <summary>Fügt eine Formularzeile an und gibt die Beschriftung zurück (zum Ein-/Ausblenden der Zeile).</summary>
    public static TextBlock Zeile(Grid g, string beschriftung, FrameworkElement eingabe, string? hilfe = null)
    {
        var zeile = g.RowDefinitions.Count;
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var l = new TextBlock { Text = beschriftung, MaxWidth = 300, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 16, 4), TextWrapping = TextWrapping.Wrap };
        if (!string.IsNullOrEmpty(hilfe)) { l.ToolTip = hilfe; eingabe.ToolTip = hilfe; }
        eingabe.Margin = new Thickness(0, 4, 0, 4);
        Grid.SetRow(l, zeile); Grid.SetRow(eingabe, zeile); Grid.SetColumn(eingabe, 1);
        g.Children.Add(l); g.Children.Add(eingabe);
        return l;
    }

    /// <summary>Formularzeile mit Erklärung aus <see cref="HilfeTexte"/> (dieselbe Quelle wie im Hilfefenster).</summary>
    public static TextBlock Zeile(Grid g, string thema, string feld, FrameworkElement eingabe, string? beschriftung = null) =>
        Zeile(g, beschriftung ?? feld, eingabe, HilfeTexte.Feld(thema, feld));

    /// <summary>Karte unter einem Formular, die die Erklärung zum gerade bearbeiteten Feld zeigt.</summary>
    public static Border Erklaerung(string thema, params (string Feld, Control Eingabe)[] felder)
    {
        var text = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Pinsel("TextGedaempft") };
        void Zeigen(string feld)
        {
            text.Inlines.Clear();
            text.Inlines.Add(new System.Windows.Documents.Run(feld + ": ") { FontWeight = FontWeights.SemiBold, Foreground = Pinsel("Text") });
            text.Inlines.Add(new System.Windows.Documents.Run(HilfeTexte.Feld(thema, feld)));
        }
        foreach (var (feld, eingabe) in felder) { var f = feld; eingabe.GotKeyboardFocus += (_, _) => Zeigen(f); }
        if (felder.Length > 0) Zeigen(felder[0].Feld);
        return Karte(text);
    }

    public static ComboBox Auswahl(IEnumerable<string> werte, string? gewaehlt)
    {
        var c = new ComboBox { ItemsSource = werte.ToList(), HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 220 };
        c.SelectedItem = gewaehlt;
        return c;
    }

    public static ScrollViewer Rollbar(UIElement inhalt) => new()
    {
        Content = inhalt, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
    };

    /// <summary>Das gerade aktive Fenster der App (für mittig darüber liegende Dialoge), sonst das Hauptfenster.</summary>
    public static Window? Besitzer()
    {
        if (Application.Current is null || !Application.Current.Dispatcher.CheckAccess()) return null;
        return Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w.IsVisible) ?? (App.Hauptfenster is { IsVisible: true } h ? h : null);
    }

    /// <summary>Dialogfenster mittig über dem aktiven Fenster; mit Hilfethema bekommt es oben rechts einen „?“-Button.</summary>
    public static Window Dialog(string titel, UIElement inhalt, double breite = 560, double hoehe = 520, string? hilfeThema = null)
    {
        UIElement kern = inhalt;
        if (hilfeThema is not null)
        {
            var d = new DockPanel();
            var hilfe = HilfeKnopf(hilfeThema);
            DockPanel.SetDock(hilfe, Dock.Right);
            d.Children.Add(hilfe); d.Children.Add(inhalt);
            kern = d;
        }
        // Mindestgröße: kleiner geschoben wird gescrollt statt abgeschnitten (waagerecht und senkrecht)
        // Inhalt folgt der sichtbaren Breite (Texte brechen um), aber nie schmaler als die Mindestbreite; darunter wird gerollt.
        if (inhalt is ScrollViewer { Content: FrameworkElement fe } sv)
        {
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            fe.MinWidth = Math.Max(300, breite - 130);
            void Anpassen() { if (sv.ViewportWidth > 0) fe.Width = Math.Max(fe.MinWidth, sv.ViewportWidth); }
            sv.ScrollChanged += (_, e) => { if (e.ViewportWidthChange != 0) Anpassen(); };
            sv.Loaded += (_, _) => Anpassen();
        }
        var besitzer = Besitzer();
        // nie größer als der freie Bildschirmbereich (kleine oder skalierte Bildschirme), sonst wären Buttons unerreichbar
        var flaeche = SystemParameters.WorkArea;
        var w = new Window
        {
            Title = titel, Width = Math.Min(breite, flaeche.Width - 40), Height = Math.Min(hoehe, flaeche.Height - 40), Owner = besitzer, MinWidth = 380, MinHeight = 280,
            WindowStartupLocation = besitzer is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            Content = new Border { Padding = new Thickness(20), Child = kern }, ShowInTaskbar = false,
        };
        if (hilfeThema is not null)
            w.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.F1) { HilfeFenster.Zeigen(hilfeThema); e.Handled = true; } };
        return w;
    }

    /// <summary>Erstes Element des Typs im visuellen Baum unterhalb von <paramref name="e"/> (z. B. der ScrollViewer einer Tabelle).</summary>
    public static T? Kind<T>(DependencyObject e) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(e); i++)
        {
            var c = VisualTreeHelper.GetChild(e, i);
            if (c is T t) return t;
            if (Kind<T>(c) is { } tief) return tief;
        }
        return null;
    }

    public static void Fehler(string text) => Meldung.Zeigen(Produkt.Name, text, Meldung.Art.Fehler, "OK");
    public static void Info(string text) => Meldung.Zeigen(Produkt.Name, text, Meldung.Art.Info, "OK");
    public static bool Frage(string text, string ja = "Ja", string nein = "Nein") =>
        Meldung.Zeigen(Produkt.Name, text, Meldung.Art.Frage, null, null, 1, ja, nein).Button == 0;
}
