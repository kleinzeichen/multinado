using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Multinado.App.Views;

/// <summary>Gemeinsame Bausteine der Oberfläche.</summary>
internal static class UiHelfer
{
    public static Brush Pinsel(string schluessel) => (Brush)Application.Current.FindResource(schluessel);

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
    public static TextBlock Abschnitt(string t) => new() { Text = t, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Pinsel("PrimaerHell"), Margin = new Thickness(0, 16, 0, 6) };
    public static TextBlock Hinweis(string t) => new() { Text = t, TextWrapping = TextWrapping.Wrap, Foreground = Pinsel("TextGedaempft"), Margin = new Thickness(0, 0, 0, 10) };

    public static Button Knopf(string text, RoutedEventHandler klick, bool sekundaer = false)
    {
        var b = new Button { Content = text };
        if (sekundaer) b.Style = (Style)Application.Current.FindResource("ButtonSekundaer");
        b.Click += klick;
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
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MaxWidth = 300 });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 160 });
        return g;
    }

    public static void Zeile(Grid g, string beschriftung, FrameworkElement eingabe, string? hilfe = null)
    {
        var zeile = g.RowDefinitions.Count;
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var l = new TextBlock { Text = beschriftung, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 16, 4), TextWrapping = TextWrapping.Wrap };
        if (hilfe is not null) { l.ToolTip = hilfe; eingabe.ToolTip = hilfe; }
        eingabe.Margin = new Thickness(0, 4, 0, 4);
        Grid.SetRow(l, zeile); Grid.SetRow(eingabe, zeile); Grid.SetColumn(eingabe, 1);
        g.Children.Add(l); g.Children.Add(eingabe);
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

    public static Window Dialog(string titel, UIElement inhalt, double breite = 560, double hoehe = 520) => new()
    {
        Title = titel, Width = breite, Height = hoehe, Owner = App.Hauptfenster, WindowStartupLocation = WindowStartupLocation.CenterOwner,
        Content = new Border { Padding = new Thickness(20), Child = inhalt }, ShowInTaskbar = false,
    };

    public static void Fehler(string text) => MessageBox.Show(App.Hauptfenster!, text, Produkt.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
    public static bool Frage(string text) => MessageBox.Show(App.Hauptfenster!, text, Produkt.Name, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
