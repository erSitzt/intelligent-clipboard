namespace IntelligentClipboard.App;

internal static class Program
{
    private const string MutexName = @"Local\IntelligentClipboard.SingleInstance";

    [STAThread]
    private static void Main(string[] args)
    {
        var settings = AppSettings.Load();

        // Zentral verteilt startet das Programm über HKLM für jeden Benutzer. Wer das für sich
        // abgewählt hat, soll es auch abgewählt bekommen – ohne Schreibrecht in HKLM geht das
        // nur so.
        var fromAutostart = args.Any(a => string.Equals(a, Autostart.AutostartArgument, StringComparison.OrdinalIgnoreCase));
        if (fromAutostart && !settings.AutostartEnabled)
            return;

        using var mutex = new Mutex(initiallyOwned: true, MutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            if (fromAutostart)
                return; // beim Anmelden kommentarlos beenden statt einen Dialog zu zeigen

            MessageBox.Show(
                "Intelligent Clipboard läuft bereits. Das Symbol finden Sie im Infobereich der Taskleiste.",
                "Intelligent Clipboard",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        Application.ThreadException += (_, e) => Log.Error("Unbehandelter Fehler im Oberflächen-Thread", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Log.Error("Unbehandelter Fehler", e.ExceptionObject as Exception);

        try
        {
            Application.Run(new TrayApplicationContext(settings));
        }
        catch (Exception ex)
        {
            Log.Error("Programm abgebrochen", ex);
            throw;
        }
    }
}
