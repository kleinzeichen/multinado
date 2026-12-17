using System.Windows.Controls;

namespace Multinado.App.Views;

/// <summary>Seite „Hilfe“: alle Hilfethemen untereinander. Zeigen() öffnet das Thema einer Seite als Fenster.</summary>
public sealed class HilfeView : UserControl
{
    public HilfeView()
    {
        var p = new StackPanel { Margin = new System.Windows.Thickness(0, 0, 16, 0) };
        foreach (var name in MainWindow.Bereiche)
            if (HilfeTexte.Seiten.TryGetValue(name, out var t)) p.Children.Add(TextAnzeige.Erzeugen(t));
        Content = UiHelfer.Rollbar(p);
    }

    public static void Zeigen(string seite) =>
        TextAnzeige.Fenster("Hilfe", HilfeTexte.Seiten.GetValueOrDefault(seite) ?? HilfeTexte.Seiten["Hilfe"]);
}
