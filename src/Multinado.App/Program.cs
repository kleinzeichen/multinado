using Velopack;

namespace Multinado.App;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Velopack muss als Erstes laufen (Install-/Update-/Uninstall-Hooks).
        VelopackApp.Build().OnBeforeUninstallFastCallback(_ => Infobereich.AutostartEntfernen()).Run();
        // Nur ein Multinado je Windows-Benutzer: ein zweiter Start holt das laufende Fenster nach vorn.
        // Entwicklerläufe (--selbsttest, --abruftest) sind ausgenommen.
        Mutex? einzel = null;
        if (!args.Any(a => a is "--selbsttest" or "--abruftest"))
        {
            einzel = new Mutex(false, Infobereich.Einzelinstanz);
            bool frei;
            try { frei = einzel.WaitOne(args.Contains("--neustart") ? 15000 : 0); }
            catch (AbandonedMutexException) { frei = true; }
            if (!frei)
            {
                try { using var signal = EventWaitHandle.OpenExisting(Infobereich.ZeigenSignal); signal.Set(); } catch { }
                return;
            }
        }
        try
        {
            var app = new App();
            app.InitializeComponent();
            app.Run();
        }
        finally { try { einzel?.ReleaseMutex(); } catch { } einzel?.Dispose(); }
    }
}
