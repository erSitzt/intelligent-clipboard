using System.Text.Json;
using System.Text.Json.Serialization;
using IntelligentClipboard.Core;

namespace IntelligentClipboard.App;

internal sealed class AppSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>Ctrl+V abfangen. Ausgeschaltet bleibt nur der eigene Hotkey.</summary>
    public bool HookEnabled { get; set; } = true;

    /// <summary>Auch tabellarischen Text abfangen, der nicht erkennbar aus einem Tabellenprogramm stammt.</summary>
    public bool AllowGenericTabular { get; set; } = true;

    /// <summary>Nach dem Einfügen den ursprünglichen Inhalt zurückschreiben.</summary>
    public bool RestoreOriginal { get; set; } = true;

    /// <summary>Wartezeit, bevor zurückgeschrieben wird – die Zielanwendung fügt asynchron ein.</summary>
    public int RestoreDelayMs { get; set; } = 400;

    /// <summary>Alle Zwischenablage-Formate sichern statt nur den Text (mehr Speicher, bessere Wiederherstellung).</summary>
    public bool RestoreAllFormats { get; set; }

    /// <summary>Bei mehrfachem Einfügen derselben Kopie nur einmal fragen.</summary>
    public bool AskOncePerCopy { get; set; } = true;

    public string LastProfileId { get; set; } = "pipe";

    public string CustomDelimiter { get; set; } = " -- ";

    /// <summary>
    /// Nur für die zentrale Bereitstellung: Der Autostart-Eintrag liegt in HKLM und lässt sich
    /// von einem normalen Benutzer nicht entfernen. Steht das hier auf <c>false</c>, beendet
    /// sich das Programm sofort, wenn es aus dem Autostart heraus gestartet wurde. Die
    /// Einstellung liegt im Benutzerprofil und übersteht damit jede Paketaktualisierung.
    /// </summary>
    public bool AutostartEnabled { get; set; } = true;

    public bool PickerHotkeyEnabled { get; set; } = true;

    public bool QuickHotkeyEnabled { get; set; } = true;

    public List<FormatProfile> Profiles { get; set; } = [.. FormatProfile.CreateDefaults()];

    [JsonIgnore]
    public FormatProfile LastProfile =>
        Profiles.FirstOrDefault(p => p.Id == LastProfileId) ?? Profiles[0];

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(AppPaths.SettingsFile))
            {
                var json = File.ReadAllText(AppPaths.SettingsFile);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    loaded.EnsureProfiles();
                    return loaded;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("Einstellungen konnten nicht gelesen werden, es gelten die Vorgaben", ex);
        }

        var settings = new AppSettings();
        settings.Save();
        return settings;
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(AppPaths.SettingsFile, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch (Exception ex)
        {
            Log.Error("Einstellungen konnten nicht gespeichert werden", ex);
        }
    }

    /// <summary>Nach einem Update fehlende Standardprofile ergänzen, eigene Profile bleiben erhalten.</summary>
    private void EnsureProfiles()
    {
        if (Profiles.Count == 0)
        {
            Profiles = [.. FormatProfile.CreateDefaults()];
            return;
        }

        foreach (var builtin in FormatProfile.CreateDefaults())
        {
            if (!Profiles.Any(p => p.Id == builtin.Id))
                Profiles.Add(builtin);
        }
    }
}
