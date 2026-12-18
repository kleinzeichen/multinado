using System.Windows;
using System.Windows.Controls;

namespace Multinado.App.Views;

/// <summary>Seite „Hilfe“: öffnet das Hilfefenster und zeigt die Themen zum Anklicken.</summary>
public sealed class HilfeView : UserControl
{
    public HilfeView()
    {
        var p = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        p.Children.Add(UiHelfer.Titel("Hilfe"));
        p.Children.Add(UiHelfer.Hinweis("Die Hilfe öffnet sich in einem eigenen Fenster. Schiebe es neben Multinado, dann kannst du lesen und gleichzeitig eingeben. Auf jeder Seite und in jedem Dialog öffnet der Button „?“ oben rechts (oder die Taste F1) die passende Stelle."));
        var themen = new WrapPanel();
        foreach (var t in HilfeTexte.Themen)
        {
            var thema = t;
            themen.Children.Add(UiHelfer.Knopf(thema, (_, _) => HilfeFenster.Zeigen(thema), sekundaer: true));
        }
        p.Children.Add(UiHelfer.Leiste(UiHelfer.Knopf("Hilfe-Fenster öffnen", (_, _) => HilfeFenster.Zeigen("Übersicht"))));
        p.Children.Add(UiHelfer.Abschnitt("Themen"));
        p.Children.Add(themen);
        Content = UiHelfer.Rollbar(p);
    }
}
