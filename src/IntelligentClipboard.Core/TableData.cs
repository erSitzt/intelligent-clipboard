namespace IntelligentClipboard.Core;

/// <summary>
/// Ein geparster Zellbereich. Zeilen können unterschiedlich lang sein (<see cref="IsRagged"/>);
/// die Formatter füllen bei Bedarf auf <see cref="ColumnCount"/> auf.
/// </summary>
public sealed class TableData
{
    public static readonly TableData Empty = new(Array.Empty<string[]>());

    public TableData(IReadOnlyList<string[]> rows)
    {
        Rows = rows;

        var max = 0;
        var min = int.MaxValue;
        var multiline = false;
        foreach (var row in rows)
        {
            if (row.Length > max) max = row.Length;
            if (row.Length < min) min = row.Length;
            if (!multiline)
            {
                foreach (var cell in row)
                {
                    if (cell.IndexOf('\n') >= 0 || cell.IndexOf('\r') >= 0)
                    {
                        multiline = true;
                        break;
                    }
                }
            }
        }

        ColumnCount = max;
        IsRagged = rows.Count > 0 && min != max;
        HasMultilineCell = multiline;
    }

    public IReadOnlyList<string[]> Rows { get; }

    public int RowCount => Rows.Count;

    /// <summary>Breiteste Zeile.</summary>
    public int ColumnCount { get; }

    public bool IsRagged { get; }

    public bool HasMultilineCell { get; }

    /// <summary>
    /// Der Quelltext endete mit einem Zeilenumbruch. Excel hängt ihn immer an; nur wer ihn
    /// kennt, kann das Original zeichengenau wiederherstellen.
    /// </summary>
    public bool HadTrailingNewline { get; init; }

    public bool IsEmpty => Rows.Count == 0;

    /// <summary>
    /// Verkleinerte Kopie für die Vorschau. Ein Bereich mit 100.000 Zeilen soll nicht bei jedem
    /// Klick im Auswahlfenster komplett formatiert werden.
    /// </summary>
    public TableData Truncate(int maxRows, int maxColumns)
    {
        if (RowCount <= maxRows && ColumnCount <= maxColumns)
            return this;

        var rows = new List<string[]>(Math.Min(RowCount, maxRows));
        for (var r = 0; r < Math.Min(RowCount, maxRows); r++)
        {
            var take = Math.Min(Rows[r].Length, maxColumns);
            var row = new string[take];
            Array.Copy(Rows[r], row, take);
            rows.Add(row);
        }

        return new TableData(rows);
    }

    /// <summary>Zelle mit Auffüllung auf <see cref="ColumnCount"/>, damit Formatter nicht prüfen müssen.</summary>
    public string Cell(int row, int column)
    {
        var r = Rows[row];
        return column < r.Length ? r[column] : string.Empty;
    }
}
