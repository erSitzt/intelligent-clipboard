namespace IntelligentClipboard.Core;

public enum ClipboardKind
{
    /// <summary>Nichts, was sinnvoll umformatiert werden könnte – Ctrl+V bleibt unangetastet.</summary>
    NichtTabellarisch,

    /// <summary>Sicher aus einem Tabellenprogramm (Excel, Calc, …).</summary>
    Tabellenprogramm,

    /// <summary>Sieht nach Spalten aus, kommt aber nicht erkennbar aus einem Tabellenprogramm.</summary>
    GenerischTabellarisch,
}

/// <summary>
/// Entscheidet allein anhand der Zwischenablage-Formatnamen und des Textes, ob eine Abfrage
/// überhaupt lohnt. Bewusst konservativ: ein falsch geschlucktes Ctrl+V ist teurer als
/// eine verpasste Umwandlung.
/// </summary>
public static class TabularHeuristics
{
    /// <summary>Formate, die nur Tabellenprogramme ablegen.</summary>
    private static readonly string[] SpreadsheetFormats =
    [
        "Biff12", "Biff8", "Biff5", "Biff",
        "XML Spreadsheet",
        "Csv",
        "Star Embed Source (XML)",
        "StarCalc",
        "application/x-openoffice-sylk",
        "Sylk",
    ];

    public static ClipboardKind Classify(
        IReadOnlyCollection<string>? formatNames,
        string? text,
        bool allowGeneric = true)
    {
        if (string.IsNullOrEmpty(text))
            return ClipboardKind.NichtTabellarisch;

        var hasTab = text.IndexOf('\t') >= 0;
        var hasNewline = text.IndexOf('\n') >= 0 || text.IndexOf('\r') >= 0;

        // Eine einzelne Zelle ohne Tabulator und ohne Umbruch hat kein Trennzeichen,
        // an dem sich etwas ändern ließe.
        if (!hasTab && !hasNewline)
            return ClipboardKind.NichtTabellarisch;

        if (formatNames is { Count: > 0 })
        {
            foreach (var name in formatNames)
            {
                foreach (var known in SpreadsheetFormats)
                {
                    if (string.Equals(name, known, StringComparison.OrdinalIgnoreCase))
                        return ClipboardKind.Tabellenprogramm;
                }
            }
        }

        if (!allowGeneric || !hasTab)
            return ClipboardKind.NichtTabellarisch;

        return LooksLikeColumns(text) ? ClipboardKind.GenerischTabellarisch : ClipboardKind.NichtTabellarisch;
    }

    /// <summary>
    /// Fließtext mit einem versehentlichen Tabulator soll nicht als Tabelle gelten. Darum:
    /// entweder mehrere Zeilen mit identischer Spaltenzahl, oder eine Zeile mit mindestens
    /// zwei Tabulatoren.
    /// </summary>
    private static bool LooksLikeColumns(string text)
    {
        var table = TsvTableParser.Parse(text);
        if (table.IsEmpty || table.ColumnCount < 2)
            return false;

        if (table.RowCount == 1)
            return table.ColumnCount >= 3; // eine Zeile => mindestens zwei Tabulatoren

        return !table.IsRagged;
    }
}
