using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Multinado.App.Views;

namespace Multinado.App;

/// <summary>Startfahne: Wortmarke auf Nachtblau, 1,5 Sekunden, dann ausblenden.</summary>
public sealed class SplashFenster : Window
{
    public SplashFenster()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Topmost = true;
        Focusable = false;
        var inhalt = new StackPanel();
        inhalt.Children.Add(UiHelfer.Marke(120));
        inhalt.Children.Add(new TextBlock
        {
            Text = $"Version {Produkt.Version} · {Produkt.Zusatz}", Foreground = UiHelfer.Pinsel("TextGedaempft"),
            HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 0, 0),
        });
        Content = new Border
        {
            Background = UiHelfer.Pinsel("Seite"), CornerRadius = new CornerRadius(20), Padding = new Thickness(44, 34, 52, 30), Margin = new Thickness(24),
            BorderBrush = UiHelfer.Pinsel("Rand"), BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 0, Opacity = 0.6, Color = Color.FromRgb(0x38, 0xBD, 0xF8) },
            Child = inhalt,
        };
    }

    public void Starten()
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2000) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            var aus = new DoubleAnimation(0, TimeSpan.FromMilliseconds(300));
            aus.Completed += (_, _) => Close();
            BeginAnimation(OpacityProperty, aus);
        };
        t.Start();
    }
}
