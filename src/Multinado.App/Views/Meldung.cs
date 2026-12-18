using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Multinado.App.Views;

/// <summary>
/// Eigener Meldungs- und Fragedialog im Aussehen von Multinado (ersetzt die Windows-MessageBox).
/// Liegt mittig über dem aktiven Fenster. Standard (Eingabetaste) ist der Button mit Index <c>standard</c>, der letzte schließt mit Escape.
/// Bei riskanten Entscheidungen ist der Standard die sichere Wahl.
/// </summary>
internal static class Meldung
{
    public enum Art { Info, Frage, Warnung, Fehler }

    /// <summary>Ergebnis: Index des gedrückten Buttons (-1 = Fenster geschlossen) und Zustand der optionalen Checkbox.</summary>
    public readonly record struct Antwort(int Button, bool Haken);

    public static Antwort Zeigen(string titel, string text, Art art, params string[] buttons) =>
        Zeigen(titel, text, art, null, null, 0, buttons);

    public static Antwort Zeigen(string titel, string text, Art art, string? checkbox, UIElement? zusatz, int standard, params string[] buttons)
    {
        var farbe = art switch { Art.Fehler => "Fehler", Art.Warnung => "Warnung", Art.Frage => "Primaer", _ => "Akzent" };
        var zeichen = art switch { Art.Fehler or Art.Warnung => "!", Art.Frage => "?", _ => "i" };
        var symbol = new Grid { Width = 40, Height = 40, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 16, 0) };
        symbol.Children.Add(new Ellipse { Stroke = UiHelfer.Pinsel(farbe), StrokeThickness = 2.5 });
        symbol.Children.Add(new TextBlock { Text = zeichen, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = UiHelfer.Pinsel(farbe), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });

        var rechts = new StackPanel();
        rechts.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 14, Margin = new Thickness(0, 0, 0, 12) });
        if (zusatz is not null) rechts.Children.Add(zusatz);
        CheckBox? haken = null;
        if (checkbox is not null) { haken = new CheckBox { Content = new TextBlock { Text = checkbox, TextWrapping = TextWrapping.Wrap }, Margin = new Thickness(0, 0, 0, 12) }; rechts.Children.Add(haken); }

        var oben = new DockPanel();
        DockPanel.SetDock(symbol, Dock.Left);
        oben.Children.Add(symbol); oben.Children.Add(rechts);

        Window? fenster = null;
        var ergebnis = -1;
        var leiste = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        for (var i = 0; i < buttons.Length; i++)
        {
            var nr = i;
            var b = UiHelfer.Knopf(buttons[i], (_, _) => { ergebnis = nr; fenster!.Close(); }, sekundaer: i > 0);
            b.MinWidth = 90;
            if (i == standard) b.IsDefault = true;
            if (i == buttons.Length - 1) b.IsCancel = true;
            leiste.Children.Add(b);
        }
        var inhalt = new DockPanel();
        DockPanel.SetDock(leiste, Dock.Bottom);
        inhalt.Children.Add(leiste); inhalt.Children.Add(oben);

        var besitzer = UiHelfer.Besitzer();
        fenster = new Window
        {
            Title = titel, Width = 520, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = besitzer is null,
            Owner = besitzer, WindowStartupLocation = besitzer is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            Content = new Border { Padding = new Thickness(22, 20, 22, 16), Child = inhalt },
        };
        if (besitzer is null)
        {
            // Ohne Hauptfenster (z. B. beim Start) greift die Design-Vorgabe nicht automatisch.
            fenster.Background = UiHelfer.Pinsel("Seite");
            fenster.Foreground = UiHelfer.Pinsel("Text");
            fenster.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        }
        fenster.ShowDialog();
        return new Antwort(ergebnis, haken?.IsChecked == true);
    }
}
