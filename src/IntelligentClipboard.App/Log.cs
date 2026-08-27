using System.Text;

namespace IntelligentClipboard.App;

/// <summary>
/// Schlankes Protokoll. Ohne das ist ein globaler Tastatur-Hook praktisch nicht zu diagnostizieren –
/// man sieht sonst nur, dass „nichts passiert".
/// </summary>
internal static class Log
{
    private const long MaxBytes = 512 * 1024;
    private static readonly Lock Gate = new();

    public static string FilePath { get; } = Path.Combine(AppPaths.DataDirectory, "log.txt");

    public static void Info(string message) => Write("INFO ", message);

    public static void Warn(string message) => Write("WARN ", message);

    public static void Error(string message, Exception? ex = null) =>
        Write("FEHLER", ex is null ? message : $"{message}: {ex}");

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                Roll();
                File.AppendAllText(
                    FilePath,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level} {message}{Environment.NewLine}",
                    Encoding.UTF8);
            }
        }
        catch
        {
            // Ein fehlgeschlagenes Protokoll darf die App nie stören.
        }
    }

    private static void Roll()
    {
        var info = new FileInfo(FilePath);
        if (!info.Exists || info.Length < MaxBytes)
            return;

        var previous = FilePath + ".1";
        if (File.Exists(previous))
            File.Delete(previous);
        File.Move(FilePath, previous);
    }
}

internal static class AppPaths
{
    public static string DataDirectory { get; } = CreateDataDirectory();

    public static string SettingsFile => Path.Combine(DataDirectory, "settings.json");

    private static string CreateDataDirectory()
    {
        var path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "IntelligentClipboard");
        Directory.CreateDirectory(path);
        return path;
    }
}
