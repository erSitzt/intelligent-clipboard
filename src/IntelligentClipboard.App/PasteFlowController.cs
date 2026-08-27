using System.Media;
using IntelligentClipboard.App.Forms;
using IntelligentClipboard.App.Interop;
using IntelligentClipboard.Core;
using IntelligentClipboard.Core.Formatting;

namespace IntelligentClipboard.App;

internal enum PasteTrigger
{
    /// <summary>Abgefangenes Strg+V.</summary>
    AbgefangenesEinfuegen,

    /// <summary>Strg+Umschalt+V – Abfrage erzwingen.</summary>
    AbfrageErzwungen,

    /// <summary>Strg+Alt+V – ohne Abfrage im letzten Format.</summary>
    OhneAbfrage,
}

/// <summary>Der Ablauf zwischen abgefangenem Tastendruck und tatsächlichem Einfügen.</summary>
internal sealed class PasteFlowController(AppSettings settings, ClipboardWatcher watcher)
{
    private const int FocusSettleMs = 60;

    private string? _rememberedText;
    private FormatProfile? _rememberedProfile;
    private bool _running;

    public async Task RunAsync(PasteTrigger trigger)
    {
        if (_running)
            return;

        _running = true;
        try
        {
            await ExecuteAsync(trigger).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Log.Error($"Einfügen ({trigger}) fehlgeschlagen", ex);
        }
        finally
        {
            _running = false;
            HookState.PickerOpen = false;
            HookState.Injecting = false;
        }
    }

    private async Task ExecuteAsync(PasteTrigger trigger)
    {
        var target = NativeMethods.GetForegroundWindow();

        watcher.Refresh();
        var snapshot = watcher.Current;

        if (string.IsNullOrEmpty(snapshot.Text))
        {
            Log.Info("Kein Text in der Zwischenablage – nichts zu tun");
            if (trigger != PasteTrigger.AbgefangenesEinfuegen)
                SystemSounds.Beep.Play();
            return;
        }

        var table = TsvTableParser.Parse(snapshot.Text);
        var profile = SelectProfile(trigger, snapshot, table);
        if (profile is null)
        {
            Log.Info("Abgebrochen – es wird nichts eingefügt");
            return;
        }

        var transformed = TableFormatter.Format(table, profile);
        if (transformed.Length == 0)
        {
            Log.Warn("Umwandlung ergab leeren Text – Zwischenablage bleibt unverändert");
            return;
        }

        var backup = settings is { RestoreOriginal: true, RestoreAllFormats: true }
            ? ClipboardHelper.CaptureAllFormats()
            : null;

        if (!ClipboardHelper.TrySetText(transformed))
            return;

        HookState.Injecting = true;

        ForegroundHelper.Activate(target);
        await Task.Delay(FocusSettleMs).ConfigureAwait(true);
        await PasteInjector.SendPasteAsync().ConfigureAwait(true);

        Log.Info($"Eingefügt als „{profile.Label}\" ({table.RowCount}×{table.ColumnCount})");

        await Task.Delay(Math.Clamp(settings.RestoreDelayMs, 0, 5000)).ConfigureAwait(true);
        HookState.Injecting = false;

        if (settings.RestoreOriginal)
            Restore(snapshot, backup);
    }

    private FormatProfile? SelectProfile(PasteTrigger trigger, ClipboardSnapshot snapshot, TableData table)
    {
        if (trigger == PasteTrigger.OhneAbfrage)
            return settings.LastProfile;

        if (trigger != PasteTrigger.AbfrageErzwungen
            && settings.AskOncePerCopy
            && _rememberedProfile is not null
            && string.Equals(_rememberedText, snapshot.Text, StringComparison.Ordinal))
        {
            Log.Info($"Gemerktes Format „{_rememberedProfile.Label}\" wird erneut verwendet");
            return _rememberedProfile;
        }

        HookState.PickerOpen = true;
        try
        {
            using var picker = new FormatPickerForm(table, settings);
            var result = picker.ShowDialog();
            if (result != DialogResult.OK || picker.Result is null)
                return null;

            var chosen = picker.Result;

            if (chosen.Id.StartsWith("__", StringComparison.Ordinal))
                settings.CustomDelimiter = chosen.Delimiter.Replace("\t", "\\t", StringComparison.Ordinal);
            else
                settings.LastProfileId = chosen.Id;

            settings.AskOncePerCopy = picker.RememberChoice;
            settings.Save();

            if (picker.RememberChoice)
            {
                _rememberedText = snapshot.Text;
                _rememberedProfile = chosen;
            }
            else
            {
                _rememberedText = null;
                _rememberedProfile = null;
            }

            return chosen;
        }
        finally
        {
            HookState.PickerOpen = false;
        }
    }

    /// <summary>
    /// Schreibt den ursprünglichen Inhalt zurück, damit dieselbe Kopie weiterhin als Raster
    /// in Excel eingefügt werden kann.
    /// </summary>
    private void Restore(ClipboardSnapshot snapshot, DataObject? backup)
    {
        var restored = backup is not null
            ? ClipboardHelper.TrySetDataObject(backup)
            : ClipboardHelper.TrySetText(snapshot.Text);

        if (restored)
            Log.Info("Ursprünglicher Inhalt der Zwischenablage wiederhergestellt");
    }
}
