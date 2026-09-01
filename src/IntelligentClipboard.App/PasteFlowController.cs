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
    private PasteChoice? _rememberedChoice;
    private bool _running;

    /// <summary>Die Entscheidung aus der Abfrage: umwandeln, unverändert einfügen oder nichts tun.</summary>
    private readonly record struct PasteChoice(PickerOutcome Outcome, FormatProfile? Profile)
    {
        public static readonly PasteChoice Abgebrochen = new(PickerOutcome.Abgebrochen, null);

        public static readonly PasteChoice Unveraendert = new(PickerOutcome.Unveraendert, null);

        public static PasteChoice Umgewandelt(FormatProfile profile) => new(PickerOutcome.Umgewandelt, profile);
    }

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
        var choice = SelectProfile(trigger, snapshot, table);

        if (choice.Outcome == PickerOutcome.Abgebrochen)
        {
            Log.Info("Abgebrochen – es wird nichts eingefügt");
            return;
        }

        if (choice.Outcome == PickerOutcome.Unveraendert)
        {
            await PasteUnchangedAsync(target).ConfigureAwait(true);
            return;
        }

        var profile = choice.Profile!;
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

    /// <summary>
    /// Esc: Das Original bleibt unangetastet in der Zwischenablage und wird nur durchgereicht.
    /// Damit kommen auch die reichen Formate beim Ziel an – ein kopierter Excel-Bereich landet
    /// in Excel oder Word wieder als Raster und nicht als Text. Nichts wiederherzustellen gibt
    /// es hinterher, weil nichts überschrieben wurde.
    /// </summary>
    private async Task PasteUnchangedAsync(IntPtr target)
    {
        HookState.Injecting = true;
        try
        {
            ForegroundHelper.Activate(target);
            await Task.Delay(FocusSettleMs).ConfigureAwait(true);
            await PasteInjector.SendPasteAsync().ConfigureAwait(true);
            Log.Info("Unverändert eingefügt");

            // Erst wenn das Ziel eingefügt hat, darf wieder abgefangen werden.
            await Task.Delay(Math.Clamp(settings.RestoreDelayMs, 0, 5000)).ConfigureAwait(true);
        }
        finally
        {
            HookState.Injecting = false;
        }
    }

    private PasteChoice SelectProfile(PasteTrigger trigger, ClipboardSnapshot snapshot, TableData table)
    {
        if (trigger == PasteTrigger.OhneAbfrage)
            return PasteChoice.Umgewandelt(settings.LastProfile);

        if (trigger != PasteTrigger.AbfrageErzwungen
            && settings.AskOncePerCopy
            && _rememberedChoice is { } remembered
            && string.Equals(_rememberedText, snapshot.Text, StringComparison.Ordinal))
        {
            Log.Info(remembered.Outcome == PickerOutcome.Unveraendert
                ? "Gemerkt: unverändert einfügen"
                : $"Gemerktes Format „{remembered.Profile!.Label}\" wird erneut verwendet");
            return remembered;
        }

        HookState.PickerOpen = true;
        try
        {
            using var picker = new FormatPickerForm(table, settings);
            var result = picker.ShowDialog();

            var choice = (result, picker.Outcome, picker.Result) switch
            {
                (DialogResult.OK, PickerOutcome.Unveraendert, _) => PasteChoice.Unveraendert,
                (DialogResult.OK, PickerOutcome.Umgewandelt, { } gewaehlt) => PasteChoice.Umgewandelt(gewaehlt),
                _ => PasteChoice.Abgebrochen,
            };

            if (choice.Outcome == PickerOutcome.Abgebrochen)
                return choice;

            if (choice.Profile is { } chosen)
            {
                if (chosen.Id.StartsWith("__", StringComparison.Ordinal))
                    settings.CustomDelimiter = chosen.Delimiter.Replace("\t", "\\t", StringComparison.Ordinal);
                else
                    settings.LastProfileId = chosen.Id;
            }

            settings.AskOncePerCopy = picker.RememberChoice;
            settings.Save();

            if (picker.RememberChoice)
            {
                _rememberedText = snapshot.Text;
                _rememberedChoice = choice;
            }
            else
            {
                _rememberedText = null;
                _rememberedChoice = null;
            }

            return choice;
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
