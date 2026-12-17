using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Multinado.App.Views;

/// <summary>Version, Hersteller, Impressum, Datenschutz, Versionsverlauf.</summary>
public sealed class InfoView : UserControl
{
    public InfoView()
    {
        var p = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        p.Children.Add(new ContentControl { Content = UiHelfer.Marke(72), Margin = new Thickness(0, 0, 0, 12), HorizontalAlignment = HorizontalAlignment.Left });

        var g = UiHelfer.Formular();
        void W(string k, string v) => UiHelfer.Zeile(g, k, new TextBox { Text = v, IsReadOnly = true, BorderThickness = new Thickness(0), Background = System.Windows.Media.Brushes.Transparent, TextWrapping = TextWrapping.Wrap });
        var version = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        var vl = TextAnzeige.Link(Produkt.Version + " (Versionsverlauf anzeigen)", "https://versionsverlauf.invalid/");
        vl.RequestNavigate += (_, e) => { e.Handled = true; Versionsverlauf(); };
        version.Inlines.Add(vl);
        UiHelfer.Zeile(g, "Version", version);
        W("Datenbank", App.Db.Pfad);
        W("Betriebssystem", Environment.OSVersion.VersionString);
        p.Children.Add(UiHelfer.Karte(g));

        p.Children.Add(UiHelfer.Abschnitt("Hersteller"));
        var h = new TextBlock { TextWrapping = TextWrapping.Wrap };
        h.Inlines.Add(new Run($"{Produkt.Hersteller} ({Produkt.Herausgeber})"));
        h.Inlines.Add(new LineBreak());
        h.Inlines.Add(new Run(Produkt.Anschrift));
        h.Inlines.Add(new LineBreak());
        h.Inlines.Add(TextAnzeige.Link(Produkt.HerstellerWebseite.Replace("https://", ""), Produkt.HerstellerWebseite));
        h.Inlines.Add(new Run("   "));
        h.Inlines.Add(TextAnzeige.Link(Produkt.KontaktEmail, "mailto:" + Produkt.KontaktEmail));
        p.Children.Add(UiHelfer.Karte(h));

        p.Children.Add(UiHelfer.Leiste(
            UiHelfer.Knopf("Versionsverlauf …", (_, _) => Versionsverlauf()),
            UiHelfer.Knopf("Impressum …", (_, _) => TextAnzeige.Fenster("Impressum", Produkt.Ressource("impressum.md")), true),
            UiHelfer.Knopf("Datenschutz …", (_, _) => TextAnzeige.Fenster("Datenschutz", Produkt.Ressource("datenschutz.md")), true)));
        Content = UiHelfer.Rollbar(p);
    }

    public static void Versionsverlauf() =>
        TextAnzeige.Fenster("Versionsverlauf", Produkt.Ressource("Versionsverlauf.md") is { Length: > 0 } t ? t : "Kein Versionsverlauf vorhanden.");
}
