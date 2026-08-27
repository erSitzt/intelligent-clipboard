using IntelligentClipboard.App.Interop;
using IntelligentClipboard.Core;

namespace IntelligentClipboard.App;

/// <summary>
/// Hört auf <c>WM_CLIPBOARDUPDATE</c> und hält den aktuellen Inhalt vorbereitet bereit.
/// Der Tastatur-Hook greift später nur noch auf das Ergebnis zu und fasst die Zwischenablage
/// selbst nie an – sie ist ein gesperrtes, systemweit geteiltes Objekt und viel zu langsam
/// für eine Hook-Prozedur.
/// </summary>
internal sealed class ClipboardWatcher : IDisposable
{
    private const int ReadAttempts = 4;
    private const int ReadRetryDelayMs = 40;

    private readonly AppSettings _settings;
    private readonly IntPtr _hwnd;
    private bool _listening;

    public ClipboardWatcher(AppSettings settings, IntPtr hwnd)
    {
        _settings = settings;
        _hwnd = hwnd;

        _listening = NativeMethods.AddClipboardFormatListener(hwnd);
        if (!_listening)
            Log.Error("Zwischenablage-Überwachung konnte nicht registriert werden");
    }

    public ClipboardSnapshot Current { get; private set; } = ClipboardSnapshot.Empty;

    public event Action<ClipboardSnapshot>? Changed;

    /// <summary>Liest die Zwischenablage neu ein. Muss auf dem STA-Thread der Oberfläche laufen.</summary>
    public void Refresh()
    {
        var snapshot = Read();
        var previousKind = Current.Kind;

        Current = snapshot;
        HookState.ClipboardIsTabular = snapshot.IsTabular;

        if (snapshot.Kind != previousKind)
            Log.Info($"Zwischenablage: {snapshot.Kind} ({snapshot.Text.Length} Zeichen, Formate: {string.Join(", ", snapshot.Formats)})");

        Changed?.Invoke(snapshot);
    }

    private ClipboardSnapshot Read()
    {
        var sequence = NativeMethods.GetClipboardSequenceNumber();

        for (var attempt = 1; attempt <= ReadAttempts; attempt++)
        {
            try
            {
                var data = Clipboard.GetDataObject();
                if (data is null)
                    return ClipboardSnapshot.Empty with { Sequence = sequence };

                var formats = data.GetFormats(autoConvert: false);
                var text = data.GetDataPresent(DataFormats.UnicodeText, autoConvert: false)
                    ? data.GetData(DataFormats.UnicodeText, autoConvert: false) as string ?? string.Empty
                    : string.Empty;

                var kind = TabularHeuristics.Classify(formats, text, _settings.AllowGenericTabular);
                return new ClipboardSnapshot(sequence, kind, text, formats);
            }
            catch (Exception ex) when (attempt < ReadAttempts)
            {
                // Ein anderes Programm hält die Zwischenablage gerade offen – kurz warten.
                Log.Warn($"Zwischenablage nicht lesbar (Versuch {attempt}): {ex.Message}");
                Thread.Sleep(ReadRetryDelayMs);
            }
            catch (Exception ex)
            {
                Log.Error("Zwischenablage konnte nicht gelesen werden", ex);
            }
        }

        return ClipboardSnapshot.Empty with { Sequence = sequence };
    }

    public void Dispose()
    {
        if (!_listening)
            return;

        NativeMethods.RemoveClipboardFormatListener(_hwnd);
        _listening = false;
    }
}
