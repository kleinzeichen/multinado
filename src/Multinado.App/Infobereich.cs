using System.IO;
using System.Windows;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Multinado.App;

/// <summary>
/// Symbol im Infobereich neben der Uhr: Multinado läuft dort weiter, wenn das Fenster geschlossen wird, ruft weiter ab und meldet neue wichtige Mails.
/// Dazu Start mit Windows (Eintrag unter HKCU\…\Run) und das Wiederöffnen, wenn Multinado ein zweites Mal gestartet wird.
/// </summary>
internal static class Infobereich
{
    const string RunSchluessel = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "Multinado";
    public const string ZeigenSignal = @"Local\Multinado-Fenster-zeigen";
    public const string Einzelinstanz = @"Local\Multinado-Einzelinstanz";

    static Forms.NotifyIcon? s_icon;
    static bool s_beenden, s_hinweisGezeigt;
    static EventWaitHandle? s_signal;
    static RegisteredWaitHandle? s_warten;

    /// <summary>Wird gerade wirklich beendet (über das Menü im Infobereich oder weil Schließen nicht in den Infobereich führt)?</summary>
    public static bool Beendet => s_beenden;

    public static void Einrichten(MainWindow fenster)
    {
        var icon = new Forms.NotifyIcon { Text = "Multinado", Visible = true };
        try
        {
            using var s = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/Multinado.ico"))!.Stream;
            icon.Icon = new System.Drawing.Icon(s, Forms.SystemInformation.SmallIconSize);
        }
        catch { icon.Icon = System.Drawing.SystemIcons.Application; }
        var menue = new Forms.ContextMenuStrip();
        menue.Items.Add("Multinado öffnen", null, (_, _) => Zeigen(fenster));
        menue.Items.Add("Jetzt abrufen", null, (_, _) => _ = Abrufdienst.StartenAsync());
        menue.Items.Add(new Forms.ToolStripSeparator());
        menue.Items.Add("Beenden", null, (_, _) => Beenden());
        icon.ContextMenuStrip = menue;
        icon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) Zeigen(fenster); };
        icon.BalloonTipClicked += (_, _) => { Zeigen(fenster); fenster.Anzeigen("Übersicht"); };
        s_icon = icon;

        Abrufdienst.StatusGeaendert += () => { if (s_icon is not null) s_icon.Text = Kurz("Multinado · " + (Abrufdienst.Laeuft ? "ruft ab …" : "bereit")); };
        Abrufdienst.NeueWichtige += wichtig =>
        {
            if (s_icon is null) return;
            var text = string.Join("\n", wichtig.Take(3).Select(m => $"{m.Absender}: {m.Betreff}"));
            if (wichtig.Count > 3) text += $"\n… und {wichtig.Count - 3} weitere";
            s_icon.ShowBalloonTip(8000, wichtig.Count == 1 ? "Neue wichtige Mail" : $"{wichtig.Count} neue wichtige Mails", Kurz(text, 250), Forms.ToolTipIcon.Info);
        };

        Abrufdienst.AbrufFehler += (name, text) =>
        {
            if (s_icon is null || fenster.IsVisible) return;   // bei offenem Fenster steht es in der Statuszeile und in „Postfächer“
            s_icon.ShowBalloonTip(10000, $"Postfach {Kurz(name, 40)} nicht abrufbar", Kurz(text, 250), Forms.ToolTipIcon.Warning);
        };

        fenster.Closing += (_, e) =>
        {
            if (s_beenden || !App.Einstellungen.Wahrheit("start.in_infobereich")) { s_beenden = true; return; }
            e.Cancel = true;
            fenster.Hide();
            if (!s_hinweisGezeigt)
            {
                s_hinweisGezeigt = true;
                s_icon?.ShowBalloonTip(5000, "Multinado läuft weiter", "Multinado ruft deine Postfächer im Hintergrund weiter ab. Über das Symbol hier öffnest oder beendest du es.", Forms.ToolTipIcon.Info);
            }
        };

        // Zweiter Programmstart: das laufende Multinado zeigt sein Fenster
        try
        {
            s_signal = new EventWaitHandle(false, EventResetMode.AutoReset, ZeigenSignal);
            s_warten = ThreadPool.RegisterWaitForSingleObject(s_signal, (_, _) => fenster.Dispatcher.BeginInvoke(() => Zeigen(fenster)), null, -1, false);
        }
        catch { }
        Application.Current.Exit += (_, _) => Aufraeumen();
    }

    static string Kurz(string s, int max = 63) => s.Length <= max ? s : s[..(max - 1)] + "…";

    public static void Zeigen(Window fenster)
    {
        var warVersteckt = !fenster.IsVisible;
        fenster.Show();
        if (warVersteckt) fenster.Dispatcher.BeginInvoke(Absturzdienst.AbgelegteAnbieten, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        if (fenster.WindowState == WindowState.Minimized) fenster.WindowState = WindowState.Normal;
        fenster.Activate();
    }

    public static void Beenden(int code = 0)
    {
        s_beenden = true;
        Application.Current.Shutdown(code);
    }

    /// <summary>Vor einem Neustart ohne Exit-Ereignis (Velopack-Update): Symbol entfernen, damit kein „Geist“ im Infobereich bleibt.</summary>
    public static void Entsorgen() { s_beenden = true; Aufraeumen(); }

    /// <summary>Velopack-Deinstallation: Autostart-Eintrag entfernen.</summary>
    public static void AutostartEntfernen()
    {
        try { using var k = Registry.CurrentUser.OpenSubKey(RunSchluessel, true); k?.DeleteValue(RunName, false); } catch { }
    }

    static void Aufraeumen()
    {
        s_warten?.Unregister(null);
        s_signal?.Dispose();
        if (s_icon is not null) { s_icon.Visible = false; s_icon.Dispose(); s_icon = null; }
    }

    /// <summary>Stabiler Startpfad: der Velopack-Starter im Programmordner überlebt Updates; ohne Installation die laufende Datei.</summary>
    static string Startpfad()
    {
        var starter = Path.Combine(BootstrapSettings.InstallOrdner, "Multinado.exe");
        return File.Exists(starter) ? starter : Environment.ProcessPath ?? starter;
    }

    /// <summary>Gleicht den Autostart-Eintrag mit der Einstellung „Mit Windows starten“ ab. Gibt eine Fehlermeldung zurück oder null.</summary>
    public static string? AutostartAbgleichen(bool an)
    {
        try
        {
            using var k = Registry.CurrentUser.CreateSubKey(RunSchluessel, true);
            var soll = $"\"{Startpfad()}\" --hintergrund";
            if (an) { if (k.GetValue(RunName) as string != soll) k.SetValue(RunName, soll); }
            else if (k.GetValue(RunName) is not null) k.DeleteValue(RunName, false);
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }
}
