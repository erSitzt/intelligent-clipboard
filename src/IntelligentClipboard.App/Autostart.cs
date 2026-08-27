using Microsoft.Win32;

namespace IntelligentClipboard.App;

/// <summary>
/// Zwei Wege in den Autostart: die zentrale Bereitstellung schreibt einen Eintrag unter
/// HKLM (gilt für alle Benutzer des PCs), eine Einzelinstallation einen unter HKCU.
/// </summary>
internal static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "IntelligentClipboard";

    /// <summary>
    /// Wird vom Setup an den Autostart-Eintrag gehängt. Nur so lässt sich ein Start durch den
    /// Autostart von einem Start durch den Benutzer unterscheiden – der Benutzer soll den
    /// zentral gesetzten Eintrag abwählen können, ohne ihn löschen zu müssen (in HKLM dürfte
    /// er das gar nicht).
    /// </summary>
    public const string AutostartArgument = "--autostart";

    /// <summary>Das Programm wurde zentral verteilt und startet über HKLM für alle Benutzer.</summary>
    public static bool IsMachineWide
    {
        get
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(RunKey);
                return key?.GetValue(ValueName) is string;
            }
            catch (Exception ex)
            {
                Log.Error("Zentraler Autostart konnte nicht gelesen werden", ex);
                return false;
            }
        }
    }

    /// <summary>Eintrag im Autostart des angemeldeten Benutzers.</summary>
    public static bool IsEnabledForUser
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey);
                return key?.GetValue(ValueName) is string value
                       && value.Contains("IntelligentClipboard", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                Log.Error("Autostart konnte nicht gelesen werden", ex);
                return false;
            }
        }
    }

    public static void SetForUser(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (key is null)
                return;

            if (enabled)
            {
                var path = Environment.ProcessPath;
                if (string.IsNullOrEmpty(path))
                {
                    Log.Warn("Autostart nicht möglich – Programmpfad unbekannt");
                    return;
                }

                key.SetValue(ValueName, $"\"{path}\" {AutostartArgument}");
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }

            Log.Info($"Autostart für diesen Benutzer {(enabled ? "aktiviert" : "deaktiviert")}");
        }
        catch (Exception ex)
        {
            Log.Error("Autostart konnte nicht geändert werden", ex);
        }
    }
}
