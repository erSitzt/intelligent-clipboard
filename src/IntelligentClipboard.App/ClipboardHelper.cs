namespace IntelligentClipboard.App;

/// <summary>
/// Die Zwischenablage ist eine systemweit geteilte Ressource; jedes Programm kann sie
/// kurzzeitig sperren. Jeder Zugriff wird deshalb wiederholt.
/// </summary>
internal static class ClipboardHelper
{
    private const int Attempts = 5;
    private const int RetryDelayMs = 40;

    public static bool TrySetText(string text)
    {
        for (var attempt = 1; attempt <= Attempts; attempt++)
        {
            try
            {
                if (string.IsNullOrEmpty(text))
                    Clipboard.Clear();
                else
                    Clipboard.SetText(text);

                return true;
            }
            catch (Exception ex)
            {
                if (attempt == Attempts)
                {
                    Log.Error("Zwischenablage konnte nicht beschrieben werden", ex);
                    return false;
                }

                Thread.Sleep(RetryDelayMs);
            }
        }

        return false;
    }

    /// <summary>
    /// Kopiert alle derzeit verfügbaren Formate in ein eigenes Objekt. Damit lässt sich später
    /// mehr als nur der Text zurückschreiben – kostet bei großen Bereichen aber Arbeitsspeicher.
    /// </summary>
    public static DataObject? CaptureAllFormats()
    {
        try
        {
            var source = Clipboard.GetDataObject();
            if (source is null)
                return null;

            var copy = new DataObject();
            foreach (var format in source.GetFormats(autoConvert: false))
            {
                try
                {
                    var data = source.GetData(format, autoConvert: false);
                    if (data is not null)
                        copy.SetData(format, data);
                }
                catch
                {
                    // Einzelne Formate (etwa verzögert gerenderte OLE-Objekte) lassen sich
                    // nicht kopieren – die übrigen sind trotzdem etwas wert.
                }
            }

            return copy;
        }
        catch (Exception ex)
        {
            Log.Error("Zwischenablage konnte nicht vollständig gesichert werden", ex);
            return null;
        }
    }

    public static bool TrySetDataObject(DataObject data)
    {
        for (var attempt = 1; attempt <= Attempts; attempt++)
        {
            try
            {
                Clipboard.SetDataObject(data, copy: true);
                return true;
            }
            catch (Exception ex)
            {
                if (attempt == Attempts)
                {
                    Log.Error("Zwischenablage konnte nicht wiederhergestellt werden", ex);
                    return false;
                }

                Thread.Sleep(RetryDelayMs);
            }
        }

        return false;
    }
}
