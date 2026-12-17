using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Multinado.App.Views;

/// <summary>Zeigt einfaches Markdown (Überschriften, **fett**, Zitat) mit klickbaren Links und Mail-Adressen.</summary>
internal static partial class TextAnzeige
{
    [GeneratedRegex(@"\*\*(.+?)\*\*|(https?://[^\s)]+)|([\w.+-]+@[\w-]+\.[\w.-]+)")]
    private static partial Regex Muster();

    public static StackPanel Erzeugen(string markdown)
    {
        var p = new StackPanel();
        TextBlock? absatz = null;
        foreach (var roh in markdown.Replace("\r", "").Split('\n'))
        {
            var zeile = roh.TrimEnd();
            if (zeile.Length == 0) { absatz = null; continue; }
            if (zeile.StartsWith("# ")) { p.Children.Add(UiHelfer.Titel(zeile[2..])); absatz = null; continue; }
            if (zeile.StartsWith("## ")) { p.Children.Add(UiHelfer.Abschnitt(zeile[3..])); absatz = null; continue; }
            if (zeile.StartsWith("### ")) { p.Children.Add(new TextBlock { Text = zeile[4..], FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 2), TextWrapping = TextWrapping.Wrap }); absatz = null; continue; }
            var zitat = zeile.StartsWith("> ");
            if (zitat) zeile = zeile[2..];
            var liste = zeile.StartsWith("- ");
            if (liste) { zeile = "•  " + zeile[2..]; absatz = null; }
            if (absatz is null)
            {
                absatz = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(liste ? 12 : 0, 2, 0, liste ? 2 : 6) };
                if (zitat) { absatz.Foreground = UiHelfer.Pinsel("Warnung"); absatz.FontStyle = FontStyles.Italic; }
                p.Children.Add(absatz);
            }
            else absatz.Inlines.Add(new LineBreak());
            Einfuegen(absatz, zeile);
        }
        return p;
    }

    static void Einfuegen(TextBlock tb, string text)
    {
        var pos = 0;
        foreach (Match m in Muster().Matches(text))
        {
            tb.Inlines.Add(new Run(text[pos..m.Index]));
            if (m.Groups[1].Success) tb.Inlines.Add(new Bold(new Run(m.Groups[1].Value)));
            else if (m.Groups[2].Success) tb.Inlines.Add(Link(m.Value, m.Value));
            else tb.Inlines.Add(Link(m.Value, "mailto:" + m.Value));
            pos = m.Index + m.Length;
        }
        tb.Inlines.Add(new Run(text[pos..]));
    }

    public static Hyperlink Link(string text, string url)
    {
        var h = new Hyperlink(new Run(text)) { NavigateUri = new Uri(url), ToolTip = url, Foreground = UiHelfer.Pinsel("Primaer") };
        h.RequestNavigate += (_, e) => { try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); } catch { } e.Handled = true; };
        return h;
    }

    public static void Fenster(string titel, string markdown) =>
        UiHelfer.Dialog(titel, UiHelfer.Rollbar(Erzeugen(markdown)), 700, 640).ShowDialog();
}
