using Velopack;

namespace Multinado.App;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Velopack muss als Erstes laufen (Install-/Update-/Uninstall-Hooks).
        VelopackApp.Build().Run();
        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
